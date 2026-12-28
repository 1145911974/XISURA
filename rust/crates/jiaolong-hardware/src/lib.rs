use jiaolong_contracts::{PerformanceMode, PerformanceModeEvidence, TelemetrySnapshot};
use serde::{Deserialize, Serialize};
use std::fs::{self, File};
use std::io::Write;
use std::path::{Path, PathBuf};
use thiserror::Error;

/// Exact MRID6-23 MICommonInterface wire codec matching C# `MiPerformanceModeCodec`.
/// Note: device wire order is NOT the enum declaration order.
pub struct MiPerformanceModeCodec;

impl MiPerformanceModeCodec {
    pub fn try_encode(mode: PerformanceMode) -> Option<u8> {
        match mode {
            PerformanceMode::Balanced => Some(0),
            PerformanceMode::Turbo => Some(1),
            PerformanceMode::Quiet => Some(2),
            PerformanceMode::Custom => None,
        }
    }

    pub fn decode(wire_value: u8) -> Option<PerformanceMode> {
        match wire_value {
            0 => Some(PerformanceMode::Balanced),
            1 => Some(PerformanceMode::Turbo),
            2 => Some(PerformanceMode::Quiet),
            _ => None,
        }
    }
}

#[derive(Debug, Error)]
pub enum HardwareError {
    #[error("unsupported performance mode for direct EC/WMI write: {0:?}")]
    UnsupportedMode(PerformanceMode),
    #[error("hardware read failed: {0}")]
    ReadFailed(String),
    #[error("hardware write failed: {0}")]
    WriteFailed(String),
    #[error("readback mismatch: expected wire byte {expected}, observed {observed}")]
    ReadBackMismatch { expected: u8, observed: u8 },
    #[error("journal I/O error: {0}")]
    JournalIo(#[from] std::io::Error),
    #[error("journal serialization error: {0}")]
    JournalCodec(#[from] serde_json::Error),
}

pub trait HardwareProvider: Send + Sync {
    fn read_performance_mode_byte(&self) -> Result<u8, HardwareError>;
    fn write_performance_mode_byte(&self, value: u8) -> Result<(), HardwareError>;
    fn read_telemetry(&self) -> Result<TelemetrySnapshot, HardwareError>;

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
            // Attempt immediate rollback to `before` on mismatch.
            let _ = self.write_performance_mode_byte(before);
            return Err(HardwareError::ReadBackMismatch {
                expected: wire,
                observed: after,
            });
        }
        let evidence = PerformanceModeEvidence {
            captured_at_utc,
            source: "MI/19".to_owned(),
            response_offset: 4,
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

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct JournalEntry {
    pub operation_id: String,
    pub before_wire_mode: u8,
    pub target_wire_mode: u8,
    pub committed: bool,
}

/// Crash-safe atomic write-ahead journal (temp file + fsync + atomic rename).
pub struct WalJournal {
    path: PathBuf,
}

impl WalJournal {
    pub fn new(path: impl Into<PathBuf>) -> Self {
        Self { path: path.into() }
    }

    pub fn path(&self) -> &Path {
        &self.path
    }

    pub fn write(&self, entry: &JournalEntry) -> Result<(), HardwareError> {
        if let Some(parent) = self.path.parent() {
            fs::create_dir_all(parent)?;
        }
        let tmp = self.path.with_extension("json.tmp");
        let bytes = serde_json::to_vec_pretty(entry)?;
        {
            let mut file = File::create(&tmp)?;
            file.write_all(&bytes)?;
            file.sync_all()?;
        }
        fs::rename(&tmp, &self.path)?;
        Ok(())
    }

    pub fn read(&self) -> Result<Option<JournalEntry>, HardwareError> {
        if !self.path.exists() {
            return Ok(None);
        }
        let bytes = fs::read(&self.path)?;
        let entry: JournalEntry = serde_json::from_slice(&bytes)?;
        Ok(Some(entry))
    }

    pub fn clear(&self) -> Result<(), HardwareError> {
        if self.path.exists() {
            fs::remove_file(&self.path)?;
        }
        Ok(())
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::sync::Mutex;

    #[test]
    fn codec_matches_mrid6_23_wire_order() {
        assert_eq!(MiPerformanceModeCodec::try_encode(PerformanceMode::Balanced), Some(0));
        assert_eq!(MiPerformanceModeCodec::try_encode(PerformanceMode::Turbo), Some(1));
        assert_eq!(MiPerformanceModeCodec::try_encode(PerformanceMode::Quiet), Some(2));
        assert_eq!(MiPerformanceModeCodec::try_encode(PerformanceMode::Custom), None);
        assert_eq!(MiPerformanceModeCodec::decode(0), Some(PerformanceMode::Balanced));
        assert_eq!(MiPerformanceModeCodec::decode(1), Some(PerformanceMode::Turbo));
        assert_eq!(MiPerformanceModeCodec::decode(2), Some(PerformanceMode::Quiet));
        assert_eq!(MiPerformanceModeCodec::decode(9), None);
    }

    #[test]
    fn wal_journal_persists_atomically_and_clears() {
        let dir = tempfile::tempdir().unwrap();
        let journal = WalJournal::new(dir.path().join("wal.json"));
        assert!(journal.read().unwrap().is_none());

        let pending = JournalEntry {
            operation_id: "op-1".to_owned(),
            before_wire_mode: 0,
            target_wire_mode: 1,
            committed: false,
        };
        journal.write(&pending).unwrap();
        assert_eq!(journal.read().unwrap(), Some(pending.clone()));

        let committed = JournalEntry { committed: true, ..pending };
        journal.write(&committed).unwrap();
        assert_eq!(journal.read().unwrap(), Some(committed));

        journal.clear().unwrap();
        assert!(journal.read().unwrap().is_none());
    }

    struct StubHardware {
        mode: Mutex<u8>,
        corrupt_readback: bool,
    }

    impl HardwareProvider for StubHardware {
        fn read_performance_mode_byte(&self) -> Result<u8, HardwareError> {
            Ok(*self.mode.lock().unwrap())
        }
        fn write_performance_mode_byte(&self, value: u8) -> Result<(), HardwareError> {
            let mut g = self.mode.lock().unwrap();
            *g = if self.corrupt_readback && value == 1 { 2 } else { value };
            Ok(())
        }
        fn read_telemetry(&self) -> Result<TelemetrySnapshot, HardwareError> {
            Ok(TelemetrySnapshot {
                captured_at_utc: "2026-12-28T00:00:00Z".to_owned(),
                cpu_temp_c: Some(50.0),
                cpu_usage_percent: Some(12.0),
                gpu_temp_c: Some(42.0),
                gpu_usage_percent: Some(5.0),
                cpu_fan_rpm: Some(1800),
                gpu_fan_rpm: Some(1850),
                ac_power_connected: Some(true),
            })
        }
    }

    #[test]
    fn mismatch_triggers_rollback_to_previous_wire_mode() {
        let hw = StubHardware { mode: Mutex::new(0), corrupt_readback: true };
        let err = hw.apply_performance_mode(PerformanceMode::Turbo, "t".to_owned()).unwrap_err();
        assert!(matches!(err, HardwareError::ReadBackMismatch { expected: 1, observed: 2 }));
        assert_eq!(hw.read_performance_mode_byte().unwrap(), 0);
    }
}
