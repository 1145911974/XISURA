use crate::windows_telemetry::now_utc_iso_approx;
use crate::{HardwareError, HardwareProvider};
use jiaolong_contracts::{
    CapabilityEntry, CapabilityState, ControlModeId, CpuTuningPlan, DeviceCapabilities, FanPlan,
    GpuTuningPlan, KeyboardLightingPlan, QuickSettingKey, QuickSettingsState, TelemetrySnapshot,
};
use std::sync::Mutex;

/// Deterministic full-capability mock provider for tests and isolated UI development.
pub struct MockHardwareProvider {
    state: Mutex<MockState>,
}

struct MockState {
    wire_mode: u8,
    strong_cooling: bool,
    corrupt_readback: bool,
    fan_plan: Option<FanPlan>,
    cpu_plan: Option<CpuTuningPlan>,
    gpu_plan: Option<GpuTuningPlan>,
    lighting_plan: Option<KeyboardLightingPlan>,
    quick_settings: QuickSettingsState,
    ac_connected: bool,
    cpu_temp_c: f64,
    gpu_temp_c: f64,
}

impl Default for MockHardwareProvider {
    fn default() -> Self {
        Self::new(false)
    }
}

impl MockHardwareProvider {
    pub fn new(corrupt_readback: bool) -> Self {
        Self {
            state: Mutex::new(MockState {
                wire_mode: 0,
                strong_cooling: false,
                corrupt_readback,
                fan_plan: None,
                cpu_plan: None,
                gpu_plan: None,
                lighting_plan: None,
                quick_settings: QuickSettingsState::default_state(),
                ac_connected: true,
                cpu_temp_c: 54.0,
                gpu_temp_c: 44.0,
            }),
        }
    }

    pub fn set_simulated_env(&self, cpu_temp_c: f64, gpu_temp_c: f64, ac_connected: bool) {
        let mut s = self.state.lock().unwrap();
        s.cpu_temp_c = cpu_temp_c;
        s.gpu_temp_c = gpu_temp_c;
        s.ac_connected = ac_connected;
    }

    pub fn applied_cpu_plan(&self) -> Option<CpuTuningPlan> {
        self.state.lock().unwrap().cpu_plan.clone()
    }

    pub fn applied_fan_plan(&self) -> Option<FanPlan> {
        self.state.lock().unwrap().fan_plan.clone()
    }

    pub fn applied_gpu_plan(&self) -> Option<GpuTuningPlan> {
        self.state.lock().unwrap().gpu_plan.clone()
    }

    pub fn applied_lighting_plan(&self) -> Option<KeyboardLightingPlan> {
        self.state.lock().unwrap().lighting_plan.clone()
    }
}

impl HardwareProvider for MockHardwareProvider {
    fn capabilities(&self) -> DeviceCapabilities {
        let keys = [
            "performanceMode",
            "strongCooling",
            "fanCurve",
            "cpuTuning",
            "gpuTuning",
            "keyboardLighting",
            "quickSettings",
            "automation",
        ];
        DeviceCapabilities {
            board_product: "MRID6-23".to_owned(),
            bios_version: "MOCK-V39".to_owned(),
            items: keys
                .into_iter()
                .map(|k| CapabilityEntry {
                    key: k.to_owned(),
                    state: CapabilityState::Available,
                    reason: None,
                })
                .collect(),
        }
    }

    fn read_performance_mode_byte(&self) -> Result<u8, HardwareError> {
        Ok(self.state.lock().unwrap().wire_mode)
    }

    fn write_performance_mode_byte(&self, value: u8) -> Result<(), HardwareError> {
        let mut s = self.state.lock().unwrap();
        s.wire_mode = if s.corrupt_readback && value == 1 { 2 } else { value };
        Ok(())
    }

    fn read_telemetry(&self) -> Result<TelemetrySnapshot, HardwareError> {
        let s = self.state.lock().unwrap();
        let active_mode = match s.wire_mode {
            1 => ControlModeId::Turbo,
            2 => ControlModeId::Office,
            _ => ControlModeId::Gaming,
        };
        let fan_rpm = if s.strong_cooling { 5200 } else { 1950 + (s.cpu_temp_c * 14.0) as u32 };
        Ok(TelemetrySnapshot {
            captured_at_utc: now_utc_iso_approx(),
            cpu_temp_c: Some(s.cpu_temp_c),
            cpu_usage_percent: Some(18.5),
            cpu_freq_mhz: Some(4200),
            cpu_package_power_w: Some(42.0),
            gpu_temp_c: Some(s.gpu_temp_c),
            gpu_usage_percent: Some(8.0),
            gpu_power_w: Some(24.0),
            gpu_vram_used_mb: Some(1820),
            gpu_vram_total_mb: Some(8192),
            gpu_core_clock_mhz: Some(1425),
            ram_used_mb: Some(11200),
            ram_total_mb: Some(32768),
            disk_usage_percent: Some(54.2),
            battery_percent: Some(96),
            ac_power_connected: Some(s.ac_connected),
            battery_health_percent: Some(98.4),
            battery_design_mwh: Some(80000),
            battery_full_mwh: Some(78720),
            cpu_fan_rpm: Some(fan_rpm),
            gpu_fan_rpm: Some(fan_rpm.saturating_add(80)),
            active_mode: Some(active_mode),
            strong_cooling_active: Some(s.strong_cooling),
            refresh_rate_hz: Some(if s.quick_settings.is_enabled(QuickSettingKey::HighRefresh) {
                240
            } else {
                60
            }),
            ..Default::default()
        })
    }

    fn set_strong_cooling(&self, enabled: bool) -> Result<(), HardwareError> {
        let mut s = self.state.lock().unwrap();
        s.strong_cooling = enabled;
        s.quick_settings.values.insert(QuickSettingKey::StrongCooling, enabled);
        Ok(())
    }

    fn read_strong_cooling(&self) -> Result<bool, HardwareError> {
        Ok(self.state.lock().unwrap().strong_cooling)
    }

    fn apply_fan_plan(&self, plan: &FanPlan) -> Result<(), HardwareError> {
        let mut s = self.state.lock().unwrap();
        s.fan_plan = Some(plan.clone());
        Ok(())
    }

    fn apply_cpu_tuning(&self, plan: &CpuTuningPlan) -> Result<(), HardwareError> {
        let mut s = self.state.lock().unwrap();
        s.cpu_plan = Some(plan.clone());
        Ok(())
    }

    fn apply_gpu_tuning(&self, plan: &GpuTuningPlan) -> Result<(), HardwareError> {
        let mut s = self.state.lock().unwrap();
        s.gpu_plan = Some(plan.clone());
        Ok(())
    }

    fn apply_lighting(&self, plan: &KeyboardLightingPlan) -> Result<(), HardwareError> {
        let mut s = self.state.lock().unwrap();
        s.lighting_plan = Some(plan.clone());
        s.quick_settings
            .values
            .insert(QuickSettingKey::LidLogo, plan.lid_logo_enabled);
        Ok(())
    }

    fn set_quick_setting(&self, key: QuickSettingKey, enabled: bool) -> Result<(), HardwareError> {
        let mut s = self.state.lock().unwrap();
        if key == QuickSettingKey::StrongCooling {
            s.strong_cooling = enabled;
        }
        s.quick_settings.values.insert(key, enabled);
        Ok(())
    }

    fn read_quick_settings(&self) -> Result<QuickSettingsState, HardwareError> {
        Ok(self.state.lock().unwrap().quick_settings.clone())
    }
}
