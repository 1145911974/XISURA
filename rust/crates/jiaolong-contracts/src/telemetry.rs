use crate::modes::ControlModeId;
use serde::{Deserialize, Serialize};

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum CapabilityState {
    Available,
    ReadOnly,
    Unavailable,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct CapabilityEntry {
    pub key: String,
    pub state: CapabilityState,
    pub reason: Option<String>,
}

#[derive(Debug, Clone, Default, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct DeviceCapabilities {
    pub board_product: String,
    pub bios_version: String,
    pub items: Vec<CapabilityEntry>,
}

impl DeviceCapabilities {
    pub fn state_of(&self, key: &str) -> CapabilityState {
        self.items
            .iter()
            .find(|c| c.key == key)
            .map(|c| c.state)
            .unwrap_or(CapabilityState::Unavailable)
    }
}

#[derive(Debug, Clone, Default, PartialEq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct TelemetrySnapshot {
    pub captured_at_utc: String,
    pub cpu_temp_c: Option<f64>,
    pub cpu_usage_percent: Option<f64>,
    pub cpu_freq_mhz: Option<u32>,
    pub cpu_package_power_w: Option<f64>,
    pub gpu_temp_c: Option<f64>,
    pub gpu_usage_percent: Option<f64>,
    pub gpu_power_w: Option<f64>,
    pub gpu_vram_used_mb: Option<u64>,
    pub gpu_vram_total_mb: Option<u64>,
    pub gpu_core_clock_mhz: Option<u32>,
    pub ram_used_mb: Option<u64>,
    pub ram_total_mb: Option<u64>,
    pub disk_usage_percent: Option<f64>,
    pub battery_percent: Option<u8>,
    pub ac_power_connected: Option<bool>,
    pub battery_health_percent: Option<f64>,
    pub battery_design_mwh: Option<u64>,
    pub battery_full_mwh: Option<u64>,
    pub cpu_fan_rpm: Option<u32>,
    pub gpu_fan_rpm: Option<u32>,
    pub active_mode: Option<ControlModeId>,
    pub strong_cooling_active: Option<bool>,
    pub refresh_rate_hz: Option<u32>,
    #[serde(default)]
    pub cpu_name: Option<String>,
    #[serde(default)]
    pub gpu_name: Option<String>,
    #[serde(default)]
    pub cpu_logical_cores: Option<u32>,
    #[serde(default)]
    pub gpu_voltage_mv: Option<u32>,
    #[serde(default)]
    pub gpu_pstate: Option<String>,
    #[serde(default)]
    pub system_drive_used_gb: Option<f64>,
    #[serde(default)]
    pub system_drive_total_gb: Option<f64>,
    #[serde(default)]
    pub all_drives_used_gb: Option<f64>,
    #[serde(default)]
    pub all_drives_total_gb: Option<f64>,
    #[serde(default)]
    pub device_model: Option<String>,
}
