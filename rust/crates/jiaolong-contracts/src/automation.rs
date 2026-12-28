use crate::modes::ControlModeId;
use serde::{Deserialize, Serialize};

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum AutomationStrategy {
    QuietFirst,
    Balanced,
    PerformanceFirst,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AppProfileRule {
    pub exe_name: String,
    pub target_mode: ControlModeId,
    pub enabled: bool,
}

#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct ThermalHysteresisConfig {
    pub high_temp_c: f64,
    pub low_temp_c: f64,
    pub dwell_secs: u64,
    pub ema_alpha: f64,
}

impl Default for ThermalHysteresisConfig {
    fn default() -> Self {
        Self {
            high_temp_c: 82.0,
            low_temp_c: 68.0,
            dwell_secs: 6,
            ema_alpha: 0.25,
        }
    }
}

#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AutomationConfig {
    pub enabled: bool,
    pub strategy: AutomationStrategy,
    pub ac_default_mode: ControlModeId,
    pub dc_default_mode: ControlModeId,
    pub thermal: ThermalHysteresisConfig,
    pub app_rules: Vec<AppProfileRule>,
}

impl Default for AutomationConfig {
    fn default() -> Self {
        Self {
            enabled: false,
            strategy: AutomationStrategy::Balanced,
            ac_default_mode: ControlModeId::Gaming,
            dc_default_mode: ControlModeId::Office,
            thermal: ThermalHysteresisConfig::default(),
            app_rules: vec![],
        }
    }
}

#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AutomationDecision {
    pub recommended_mode: ControlModeId,
    pub should_switch: bool,
    pub reason: String,
    pub filtered_cpu_temp_c: Option<f64>,
    pub filtered_gpu_temp_c: Option<f64>,
}

#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AutomationStatus {
    pub enabled: bool,
    pub strategy: AutomationStrategy,
    pub manual_override_active: bool,
    pub last_decision: Option<AutomationDecision>,
}
