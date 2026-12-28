use crate::automation::{AutomationConfig, AutomationStatus};
use crate::controls::{
    CpuTuningPlan, FanPlan, GpuTuningPlan, KeyboardLightingPlan, QuickSettingKey,
    QuickSettingsState,
};
use crate::modes::{
    BackgroundAssetDescriptor, ControlModeId, PerformanceMode, TurboBranchTier,
};
use crate::presets::{ModePreset, PresetCatalogState};
use crate::telemetry::{DeviceCapabilities, TelemetrySnapshot};
use serde::{Deserialize, Serialize};
use std::collections::BTreeMap;
use thiserror::Error;

pub const PROTOCOL_VERSION: u32 = 2;
pub const DEFAULT_RUST_PIPE_NAME: &str = r"\\.\pipe\Jiaolong.ControlCenter.Rust.v2";
pub const MAX_FRAME_BYTES: usize = 1_048_576;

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
    pub strong_cooling_active: bool,
}

#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(tag = "type", rename_all = "camelCase")]
pub enum HardwareCommand {
    Ping {
        operation_id: String,
    },
    GetCapabilities {
        operation_id: String,
    },
    GetTelemetry {
        operation_id: String,
    },
    GetBackgroundCatalog {
        operation_id: String,
    },
    SetPerformanceMode {
        operation_id: String,
        logical_mode: ControlModeId,
        mode: PerformanceMode,
    },
    ApplyTurboBranch {
        operation_id: String,
        tier: TurboBranchTier,
    },
    SetStrongCooling {
        operation_id: String,
        enabled: bool,
    },
    ApplyFanPlan {
        operation_id: String,
        plan: FanPlan,
    },
    ApplyCpuTuning {
        operation_id: String,
        plan: CpuTuningPlan,
    },
    ApplyGpuTuning {
        operation_id: String,
        plan: GpuTuningPlan,
    },
    ApplyLighting {
        operation_id: String,
        plan: KeyboardLightingPlan,
    },
    SetQuickSetting {
        operation_id: String,
        key: QuickSettingKey,
        enabled: bool,
    },
    GetQuickSettings {
        operation_id: String,
    },
    GetPresetCatalog {
        operation_id: String,
    },
    SavePreset {
        operation_id: String,
        preset: ModePreset,
    },
    GetAutomationConfig {
        operation_id: String,
    },
    UpdateAutomationConfig {
        operation_id: String,
        config: AutomationConfig,
    },
    ReleaseManualOverride {
        operation_id: String,
    },
}

#[derive(Debug, Clone, Default, PartialEq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct CommandResult {
    pub operation_id: String,
    pub state: Option<CommandState>,
    pub mutation: Option<HardwareMutation>,
    pub error: Option<ServiceError>,
    pub verified_performance_mode: Option<PerformanceMode>,
    pub mode_evidence: Option<PerformanceModeEvidence>,
    pub execution_state: Option<ControlExecutionState>,
    pub telemetry: Option<TelemetrySnapshot>,
    pub capabilities: Option<DeviceCapabilities>,
    pub quick_settings: Option<QuickSettingsState>,
    pub preset_catalog: Option<PresetCatalogState>,
    pub automation_config: Option<AutomationConfig>,
    pub automation_status: Option<AutomationStatus>,
    pub backgrounds: Option<Vec<BackgroundAssetDescriptor>>,
    pub recovery_note: Option<String>,
}

#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(tag = "event", rename_all = "camelCase")]
pub enum ServiceEvent {
    TelemetryUpdated { snapshot: TelemetrySnapshot },
    ModeChanged { logical_mode: ControlModeId, native_mode: PerformanceMode },
    AutomationUpdated { status: AutomationStatus },
    RecoveryNotice { message: String },
}

#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(tag = "kind", rename_all = "camelCase")]
pub enum MessagePayload {
    Command { command: HardwareCommand },
    Result { result: CommandResult },
    Event { event: ServiceEvent },
}

#[derive(Debug, Clone, PartialEq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct MessageEnvelope {
    pub protocol_version: u32,
    pub message_id: String,
    pub payload: MessagePayload,
}

#[derive(Debug, Error)]
pub enum FrameCodecError {
    #[error("invalid frame length: {0}")]
    InvalidLength(usize),
    #[error("invalid UTF-8 frame payload: {0}")]
    InvalidUtf8(#[from] std::string::FromUtf8Error),
    #[error("invalid JSON frame payload: {0}")]
    InvalidJson(#[from] serde_json::Error),
    #[error("I/O error while reading/writing frame: {0}")]
    Io(#[from] std::io::Error),
    #[error("unexpected end of stream")]
    UnexpectedEof,
}

pub struct FrameCodec;

impl FrameCodec {
    pub fn encode(envelope: &MessageEnvelope) -> Result<Vec<u8>, FrameCodecError> {
        let json = serde_json::to_vec(envelope)?;
        if json.is_empty() || json.len() > MAX_FRAME_BYTES {
            return Err(FrameCodecError::InvalidLength(json.len()));
        }
        let mut frame = Vec::with_capacity(4 + json.len());
        frame.extend_from_slice(&(json.len() as u32).to_le_bytes());
        frame.extend_from_slice(&json);
        Ok(frame)
    }

    pub fn decode(frame: &[u8]) -> Result<MessageEnvelope, FrameCodecError> {
        if frame.len() < 4 {
            return Err(FrameCodecError::InvalidLength(frame.len()));
        }
        let len = u32::from_le_bytes([frame[0], frame[1], frame[2], frame[3]]) as usize;
        if len == 0 || len > MAX_FRAME_BYTES || frame.len() != 4 + len {
            return Err(FrameCodecError::InvalidLength(len));
        }
        let text = String::from_utf8(frame[4..].to_vec())?;
        Ok(serde_json::from_str(&text)?)
    }

    #[cfg(feature = "tokio-io")]
    pub async fn read_async<R>(reader: &mut R) -> Result<Option<MessageEnvelope>, FrameCodecError>
    where
        R: tokio::io::AsyncRead + Unpin,
    {
        use tokio::io::AsyncReadExt;
        let mut prefix = [0u8; 4];
        match reader.read_exact(&mut prefix).await {
            Ok(_) => {}
            Err(err) if err.kind() == std::io::ErrorKind::UnexpectedEof => return Ok(None),
            Err(err) => return Err(FrameCodecError::Io(err)),
        }
        let len = u32::from_le_bytes(prefix) as usize;
        if len == 0 || len > MAX_FRAME_BYTES {
            return Err(FrameCodecError::InvalidLength(len));
        }
        let mut buf = vec![0u8; len];
        reader.read_exact(&mut buf).await.map_err(|err| {
            if err.kind() == std::io::ErrorKind::UnexpectedEof {
                FrameCodecError::UnexpectedEof
            } else {
                FrameCodecError::Io(err)
            }
        })?;
        let text = String::from_utf8(buf)?;
        Ok(Some(serde_json::from_str(&text)?))
    }

    #[cfg(feature = "tokio-io")]
    pub async fn write_async<W>(writer: &mut W, envelope: &MessageEnvelope) -> Result<(), FrameCodecError>
    where
        W: tokio::io::AsyncWrite + Unpin,
    {
        use tokio::io::AsyncWriteExt;
        let frame = Self::encode(envelope)?;
        writer.write_all(&frame).await?;
        writer.flush().await?;
        Ok(())
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[tokio::test]
    async fn frame_codec_round_trips_and_rejects_oversized_or_bad_utf8() {
        let env = MessageEnvelope {
            protocol_version: PROTOCOL_VERSION,
            message_id: "msg-1".to_owned(),
            payload: MessagePayload::Command {
                command: HardwareCommand::SetPerformanceMode {
                    operation_id: "op-1".to_owned(),
                    logical_mode: ControlModeId::Custom3,
                    mode: PerformanceMode::Turbo,
                },
            },
        };
        let bytes = FrameCodec::encode(&env).unwrap();
        assert_eq!(FrameCodec::decode(&bytes).unwrap(), env);

        let mut cursor = std::io::Cursor::new(bytes);
        assert_eq!(FrameCodec::read_async(&mut cursor).await.unwrap(), Some(env));
        assert_eq!(FrameCodec::read_async(&mut cursor).await.unwrap(), None);

        let mut bad_len = vec![0xFF, 0xFF, 0xFF, 0x7F];
        assert!(matches!(FrameCodec::decode(&bad_len), Err(FrameCodecError::InvalidLength(_))));
        bad_len.clear();
        bad_len.extend_from_slice(&2u32.to_le_bytes());
        bad_len.extend_from_slice(&[0xFF, 0xFE]);
        assert!(matches!(FrameCodec::decode(&bad_len), Err(FrameCodecError::InvalidUtf8(_))));
    }
}
