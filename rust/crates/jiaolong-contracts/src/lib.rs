use serde::{Deserialize, Serialize};
use std::collections::BTreeMap;

/// Hardware performance mode matching C# `Jiaolong.Contracts.Models.PerformanceMode`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum PerformanceMode {
    Quiet,
    Balanced,
    Turbo,
    Custom,
}

/// Logical mode shown in UI & presets, matching C# `ControlModeId`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum ControlModeId {
    Office,
    Gaming,
    Turbo,
    Custom1,
    Custom2,
    Custom3,
}

impl ControlModeId {
    pub fn default_hardware_mode(self) -> PerformanceMode {
        match self {
            Self::Office | Self::Custom1 => PerformanceMode::Quiet,
            Self::Gaming | Self::Custom2 => PerformanceMode::Balanced,
            Self::Turbo | Self::Custom3 => PerformanceMode::Turbo,
        }
    }

    pub fn default_slot(self) -> u8 {
        match self {
            Self::Custom1 => 1,
            Self::Custom3 => 3,
            _ => 2,
        }
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum TurboBranchTier {
    Quiet,
    Extreme,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum CommandState {
    Queued,
    Validating,
    Applying,
    Applied,
    Rejected,
    RolledBack,
    RecoveryRequired,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum ApplyState {
    Pending,
    Confirmed,
    SubmittedUnverified,
    Partial,
    Failed,
    Unknown,
    Superseded,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum HardwareMutation {
    Unknown,
    NoMutation,
    Changed,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum ErrorCode {
    InvalidFrame,
    UnsupportedProtocol,
    ValidationFailed,
    UnauthorizedClient,
    CapabilityUnavailable,
    ReadOnlySafeMode,
    DeviceMismatch,
    BiosUnsupported,
    ConflictDetected,
    CommandInProgress,
    HardwareReadFailed,
    HardwareWriteFailed,
    ReadBackMismatch,
    RollbackFailed,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct ServiceError {
    pub code: ErrorCode,
    pub operation_id: String,
    pub is_retryable: bool,
    #[serde(default)]
    pub details: BTreeMap<String, String>,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct PerformanceModeEvidence {
    pub captured_at_utc: String,
    pub source: String,
    pub response_offset: i32,
    pub raw_response_hex: String,
    pub raw_value: Option<u8>,
    pub parsed_mode: Option<PerformanceMode>,
    pub requested_mode: Option<PerformanceMode>,
    pub verification_level: String,
    pub before_raw_value: Option<u8>,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct ControlExecutionState {
    pub generation: u64,
    pub hardware_epoch: u64,
    pub logical_mode: ControlModeId,
    pub native_mode: PerformanceMode,
    pub native_mode_apply_state: ApplyState,
}

#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct TelemetrySnapshot {
    pub captured_at_utc: String,
    pub cpu_temp_c: Option<f64>,
    pub cpu_usage_percent: Option<f64>,
    pub gpu_temp_c: Option<f64>,
    pub gpu_usage_percent: Option<f64>,
    pub cpu_fan_rpm: Option<u32>,
    pub gpu_fan_rpm: Option<u32>,
    pub ac_power_connected: Option<bool>,
}

#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(tag = "type", rename_all = "camelCase")]
pub enum HardwareCommand {
    SetPerformanceMode {
        operation_id: String,
        logical_mode: ControlModeId,
        mode: PerformanceMode,
    },
    ApplyTurboBranch {
        operation_id: String,
        tier: TurboBranchTier,
    },
    GetTelemetry {
        operation_id: String,
    },
}

#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct CommandResult {
    pub operation_id: String,
    pub state: CommandState,
    pub mutation: HardwareMutation,
    pub error: Option<ServiceError>,
    pub verified_performance_mode: Option<PerformanceMode>,
    pub mode_evidence: Option<PerformanceModeEvidence>,
    pub execution_state: Option<ControlExecutionState>,
    pub telemetry: Option<TelemetrySnapshot>,
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn control_mode_maps_to_expected_hardware_mode_and_default_slot() {
        assert_eq!(ControlModeId::Office.default_hardware_mode(), PerformanceMode::Quiet);
        assert_eq!(ControlModeId::Gaming.default_hardware_mode(), PerformanceMode::Balanced);
        assert_eq!(ControlModeId::Turbo.default_hardware_mode(), PerformanceMode::Turbo);
        assert_eq!(ControlModeId::Custom1.default_hardware_mode(), PerformanceMode::Quiet);
        assert_eq!(ControlModeId::Custom2.default_hardware_mode(), PerformanceMode::Balanced);
        assert_eq!(ControlModeId::Custom3.default_hardware_mode(), PerformanceMode::Turbo);
        assert_eq!(ControlModeId::Custom1.default_slot(), 1);
        assert_eq!(ControlModeId::Custom2.default_slot(), 2);
        assert_eq!(ControlModeId::Custom3.default_slot(), 3);
    }

    #[test]
    fn command_round_trips_as_camel_case_json() {
        let cmd = HardwareCommand::SetPerformanceMode {
            operation_id: "op-174".to_owned(),
            logical_mode: ControlModeId::Custom3,
            mode: PerformanceMode::Turbo,
        };
        let json = serde_json::to_string(&cmd).unwrap();
        assert!(json.contains("\"setPerformanceMode\""));
        assert!(json.contains("\"custom3\""));
        assert!(json.contains("\"turbo\""));
        let back: HardwareCommand = serde_json::from_str(&json).unwrap();
        assert_eq!(back, cmd);
    }
}
