use jiaolong_contracts::{
    AutomationConfig, AutomationDecision, AutomationStatus, AutomationStrategy, ControlModeId,
    TelemetrySnapshot,
};

/// Exponential moving average + deadband filter that stops noisy temperature ticks
/// from bouncing the UI or triggering rapid mode flapping.
#[derive(Debug, Clone, Default)]
pub struct ThermalFilter {
    cpu_ema: Option<f64>,
    gpu_ema: Option<f64>,
    high_latched: bool,
    pending_since_sec: Option<u64>,
    pending_high: Option<bool>,
}

impl ThermalFilter {
    pub fn update(
        &mut self,
        cpu_temp_c: Option<f64>,
        gpu_temp_c: Option<f64>,
        high_c: f64,
        low_c: f64,
        dwell_secs: u64,
        alpha: f64,
        now_sec: u64,
    ) -> (Option<f64>, Option<f64>, bool) {
        let a = alpha.clamp(0.05, 1.0);
        if let Some(c) = cpu_temp_c {
            self.cpu_ema = Some(match self.cpu_ema {
                Some(prev) => prev + (c - prev) * a,
                None => c,
            });
        }
        if let Some(g) = gpu_temp_c {
            self.gpu_ema = Some(match self.gpu_ema {
                Some(prev) => prev + (g - prev) * a,
                None => g,
            });
        }

        let hottest = match (self.cpu_ema, self.gpu_ema) {
            (Some(c), Some(g)) => Some(c.max(g)),
            (Some(c), None) => Some(c),
            (None, Some(g)) => Some(g),
            (None, None) => None,
        };

        if let Some(temp) = hottest {
            let desired_high = if self.high_latched {
                temp > low_c
            } else {
                temp >= high_c
            };
            if desired_high != self.high_latched {
                if self.pending_high != Some(desired_high) {
                    self.pending_high = Some(desired_high);
                    self.pending_since_sec = Some(now_sec);
                } else if let Some(since) = self.pending_since_sec {
                    if now_sec.saturating_sub(since) >= dwell_secs {
                        self.high_latched = desired_high;
                        self.pending_high = None;
                        self.pending_since_sec = None;
                    }
                }
            } else {
                self.pending_high = None;
                self.pending_since_sec = None;
            }
        }

        (self.cpu_ema, self.gpu_ema, self.high_latched)
    }

    pub fn cpu_filtered(&self) -> Option<f64> {
        self.cpu_ema
    }

    pub fn gpu_filtered(&self) -> Option<f64> {
        self.gpu_ema
    }
}

/// Priority-ordered automation arbiter matching XISURA's control safety model:
/// ManualOverride / StrongCooling > ThermalSafety > ForegroundAppRule > AcDcRule > Strategy.
#[derive(Debug, Clone)]
pub struct AutomationEngine {
    config: AutomationConfig,
    filter: ThermalFilter,
    manual_override: bool,
    last_decision: Option<AutomationDecision>,
}

impl Default for AutomationEngine {
    fn default() -> Self {
        Self::new(AutomationConfig::default())
    }
}

impl AutomationEngine {
    pub fn new(config: AutomationConfig) -> Self {
        Self {
            config,
            filter: ThermalFilter::default(),
            manual_override: false,
            last_decision: None,
        }
    }

    pub fn config(&self) -> &AutomationConfig {
        &self.config
    }

    pub fn set_config(&mut self, config: AutomationConfig) {
        self.config = config;
    }

    pub fn mark_manual_override(&mut self, active: bool) {
        self.manual_override = active;
    }

    pub fn status(&self) -> AutomationStatus {
        AutomationStatus {
            enabled: self.config.enabled,
            strategy: self.config.strategy,
            manual_override_active: self.manual_override,
            last_decision: self.last_decision.clone(),
        }
    }

    pub fn evaluate(
        &mut self,
        snapshot: &TelemetrySnapshot,
        current_mode: ControlModeId,
        foreground_exe: Option<&str>,
        now_sec: u64,
    ) -> AutomationDecision {
        let (f_cpu, f_gpu, thermal_high) = self.filter.update(
            snapshot.cpu_temp_c,
            snapshot.gpu_temp_c,
            self.config.thermal.high_temp_c,
            self.config.thermal.low_temp_c,
            self.config.thermal.dwell_secs,
            self.config.thermal.ema_alpha,
            now_sec,
        );

        let (recommended, reason) = if !self.config.enabled {
            (current_mode, "自动调度未开启".to_owned())
        } else if self.manual_override || snapshot.strong_cooling_active == Some(true) {
            (current_mode, "手动模式锁定中".to_owned())
        } else if let Some(rule_mode) = foreground_exe.and_then(|exe| {
            self.config.app_rules.iter().find_map(|r| {
                (r.enabled && r.exe_name.eq_ignore_ascii_case(exe)).then_some(r.target_mode)
            })
        }) {
            (rule_mode, format!("命中前台应用规则 ({})", foreground_exe.unwrap_or_default()))
        } else if thermal_high {
            let target = match self.config.strategy {
                AutomationStrategy::QuietFirst => ControlModeId::Office,
                AutomationStrategy::Balanced => ControlModeId::Gaming,
                AutomationStrategy::PerformanceFirst => ControlModeId::Turbo,
            };
            (target, "温度持续高于阈值（迟滞保护）".to_owned())
        } else {
            match snapshot.ac_power_connected {
                Some(false) => (self.config.dc_default_mode, "电池供电默认策略".to_owned()),
                Some(true) => (self.config.ac_default_mode, "插电供电默认策略".to_owned()),
                None => (current_mode, "等待电源状态".to_owned()),
            }
        };

        let should_switch = self.config.enabled
            && !self.manual_override
            && snapshot.strong_cooling_active != Some(true)
            && recommended != current_mode;

        let decision = AutomationDecision {
            recommended_mode: recommended,
            should_switch,
            reason,
            filtered_cpu_temp_c: f_cpu.map(|v| (v * 10.0).round() / 10.0),
            filtered_gpu_temp_c: f_gpu.map(|v| (v * 10.0).round() / 10.0),
        };
        self.last_decision = Some(decision.clone());
        decision
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use jiaolong_contracts::AppProfileRule;

    fn snap(cpu: f64, ac: bool) -> TelemetrySnapshot {
        TelemetrySnapshot {
            cpu_temp_c: Some(cpu),
            gpu_temp_c: Some(45.0),
            ac_power_connected: Some(ac),
            ..Default::default()
        }
    }

    #[test]
    fn thermal_jitter_is_dampened_by_ema_and_dwell_hysteresis() {
        let mut engine = AutomationEngine::new(AutomationConfig {
            enabled: true,
            strategy: AutomationStrategy::PerformanceFirst,
            ac_default_mode: ControlModeId::Gaming,
            dc_default_mode: ControlModeId::Office,
            app_rules: vec![],
            thermal: jiaolong_contracts::ThermalHysteresisConfig {
                high_temp_c: 80.0,
                low_temp_c: 68.0,
                dwell_secs: 6,
                ema_alpha: 0.3,
            },
        });
        // Prime steady low temp
        let d0 = engine.evaluate(&snap(72.0, true), ControlModeId::Gaming, None, 0);
        assert!(!d0.should_switch);

        // Oscillating spike 81 / 79 / 81 must NOT flap into Turbo immediately
        for t in [1, 2, 3, 4] {
            let temp = if t % 2 == 1 { 81.0 } else { 79.0 };
            let d = engine.evaluate(&snap(temp, true), ControlModeId::Gaming, None, t);
            assert_eq!(d.recommended_mode, ControlModeId::Gaming);
            assert!(!d.should_switch);
        }

        // Sustained high heat exceeding dwell time triggers Turbo cleanly
        let mut triggered = false;
        for t in 5..=30 {
            let d = engine.evaluate(&snap(92.0, true), ControlModeId::Gaming, None, t);
            if d.should_switch && d.recommended_mode == ControlModeId::Turbo {
                triggered = true;
                break;
            }
        }
        assert!(triggered);
    }

    #[test]
    fn app_rule_ac_dc_and_manual_override_follow_priority() {
        let mut engine = AutomationEngine::new(AutomationConfig {
            enabled: true,
            strategy: AutomationStrategy::Balanced,
            ac_default_mode: ControlModeId::Gaming,
            dc_default_mode: ControlModeId::Office,
            app_rules: vec![AppProfileRule {
                exe_name: "Cyberpunk2077.exe".to_owned(),
                target_mode: ControlModeId::Turbo,
                enabled: true,
            }],
            ..Default::default()
        });

        let d_dc = engine.evaluate(&snap(50.0, false), ControlModeId::Gaming, None, 1);
        assert!(d_dc.should_switch);
        assert_eq!(d_dc.recommended_mode, ControlModeId::Office);

        let d_app = engine.evaluate(&snap(55.0, true), ControlModeId::Office, Some("cyberpunk2077.exe"), 2);
        assert!(d_app.should_switch);
        assert_eq!(d_app.recommended_mode, ControlModeId::Turbo);

        // Manual override blocks automatic switching until released
        engine.mark_manual_override(true);
        let d_lock = engine.evaluate(&snap(50.0, false), ControlModeId::Gaming, None, 3);
        assert!(!d_lock.should_switch);
        engine.mark_manual_override(false);
        let d_rel = engine.evaluate(&snap(50.0, false), ControlModeId::Gaming, None, 4);
        assert!(d_rel.should_switch);
        assert_eq!(d_rel.recommended_mode, ControlModeId::Office);
    }
}
