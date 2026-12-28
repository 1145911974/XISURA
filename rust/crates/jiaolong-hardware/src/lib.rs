pub mod mi_protocol;
pub mod mock;
pub mod ryzen_smu;
pub mod safety;
pub mod wal;
pub mod windows_telemetry;

pub use mi_protocol::*;
pub use mock::*;
pub use ryzen_smu::*;
pub use safety::*;
pub use wal::*;
pub use windows_telemetry::*;

use jiaolong_contracts::{
    CpuTuningPlan, DeviceCapabilities, FanPlan, GpuTuningPlan, KeyboardLightingPlan,
    PerformanceMode, PerformanceModeEvidence, QuickSettingKey, QuickSettingsState,
    TelemetrySnapshot,
};
use thiserror::Error;

#[derive(Debug, Error)]
pub enum HardwareError {
    #[error("unsupported performance mode for direct EC/WMI write: {0:?}")]
    UnsupportedMode(PerformanceMode),
    #[error("hardware write blocked by policy: {0}")]
    WriteBlocked(String),
    #[error("hardware read failed: {0}")]
    ReadFailed(String),
    #[error("hardware write failed: {0}")]
    WriteFailed(String),
    #[error("readback mismatch: expected wire byte {expected}, observed {observed}")]
    ReadBackMismatch { expected: u8, observed: u8 },
    #[error("invalid value: {0}")]
    InvalidValue(String),
    #[error("journal I/O error: {0}")]
    JournalIo(#[from] std::io::Error),
    #[error("journal serialization error: {0}")]
    JournalCodec(#[from] serde_json::Error),
}

pub trait HardwareProvider: Send + Sync {
    fn capabilities(&self) -> DeviceCapabilities;
    fn read_performance_mode_byte(&self) -> Result<u8, HardwareError>;
    fn write_performance_mode_byte(&self, value: u8) -> Result<(), HardwareError>;
    fn read_telemetry(&self) -> Result<TelemetrySnapshot, HardwareError>;

    fn set_strong_cooling(&self, _enabled: bool) -> Result<(), HardwareError> {
        Err(HardwareError::WriteBlocked("strong cooling unavailable in current provider".to_owned()))
    }
    fn read_strong_cooling(&self) -> Result<bool, HardwareError> {
        Ok(false)
    }
    fn apply_fan_plan(&self, _plan: &FanPlan) -> Result<(), HardwareError> {
        Err(HardwareError::WriteBlocked("fan plan write unavailable in current provider".to_owned()))
    }
    fn apply_cpu_tuning(&self, _plan: &CpuTuningPlan) -> Result<(), HardwareError> {
        Err(HardwareError::WriteBlocked("CPU tuning unavailable in current provider".to_owned()))
    }
    fn apply_gpu_tuning(&self, _plan: &GpuTuningPlan) -> Result<(), HardwareError> {
        Err(HardwareError::WriteBlocked("GPU tuning unavailable in current provider".to_owned()))
    }
    fn apply_lighting(&self, _plan: &KeyboardLightingPlan) -> Result<(), HardwareError> {
        Err(HardwareError::WriteBlocked("lighting unavailable in current provider".to_owned()))
    }
    fn set_quick_setting(&self, _key: QuickSettingKey, _enabled: bool) -> Result<(), HardwareError> {
        Err(HardwareError::WriteBlocked("quick setting unavailable in current provider".to_owned()))
    }
    fn read_quick_settings(&self) -> Result<QuickSettingsState, HardwareError> {
        Ok(QuickSettingsState::default_state())
    }

    fn apply_performance_mode(
        &self,
        requested: PerformanceMode,
        captured_at_utc: String,
    ) -> Result<(PerformanceModeEvidence, Option<u8>), HardwareError> {
        let wire = MiPerformanceModeCodec::try_encode(requested)
            .ok_or(HardwareError::UnsupportedMode(requested))?;
        let before = self.read_performance_mode_byte()?;
        self.write_performance_mode_byte(wire)?;
        let after = self.read_performance_mode_byte()?;
        if after != wire {
            let _ = self.write_performance_mode_byte(before);
            return Err(HardwareError::ReadBackMismatch {
                expected: wire,
                observed: after,
            });
        }
        let evidence = PerformanceModeEvidence {
            captured_at_utc,
            source: "MI/8".to_owned(),
            response_offset: MI_RESPONSE_INDEX as i32,
            raw_response_hex: format!("{after:02X}"),
            raw_value: Some(after),
            parsed_mode: MiPerformanceModeCodec::decode(after),
            requested_mode: Some(requested),
            verification_level: "InterfaceAcknowledged".to_owned(),
            before_raw_value: Some(before),
        };
        Ok((evidence, Some(before)))
    }
}
