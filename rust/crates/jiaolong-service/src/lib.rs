use jiaolong_contracts::{
    ApplyState, CommandResult, CommandState, ControlExecutionState, ControlModeId, ErrorCode,
    HardwareCommand, HardwareMutation, PerformanceMode, ServiceError,
};
use jiaolong_hardware::{HardwareError, HardwareProvider, JournalEntry, MiPerformanceModeCodec, WalJournal};
use std::sync::Arc;
use tokio::sync::Mutex;

pub struct ServiceRuntime<P: HardwareProvider> {
    provider: Arc<P>,
    journal: Mutex<WalJournal>,
    generation: Mutex<u64>,
}

impl<P: HardwareProvider> ServiceRuntime<P> {
    pub fn new(provider: Arc<P>, journal: WalJournal) -> Self {
        Self {
            provider,
            journal: Mutex::new(journal),
            generation: Mutex::new(0),
        }
    }

    pub async fn execute(&self, command: HardwareCommand) -> CommandResult {
        match command {
            HardwareCommand::GetTelemetry { operation_id } => match self.provider.read_telemetry() {
                Ok(snapshot) => CommandResult {
                    operation_id,
                    state: CommandState::Applied,
                    mutation: HardwareMutation::NoMutation,
                    error: None,
                    verified_performance_mode: None,
                    mode_evidence: None,
                    execution_state: None,
                    telemetry: Some(snapshot),
                },
                Err(err) => reject(operation_id, ErrorCode::HardwareReadFailed, err.to_string(), HardwareMutation::NoMutation),
            },
            HardwareCommand::SetPerformanceMode { operation_id, logical_mode, mode } => {
                let mut gen_guard = self.generation.lock().await;
                let Some(target_wire) = MiPerformanceModeCodec::try_encode(mode) else {
                    return reject(operation_id, ErrorCode::ValidationFailed, "invalid hardware mode".to_owned(), HardwareMutation::NoMutation);
                };
                let before_wire = match self.provider.read_performance_mode_byte() {
                    Ok(v) => v,
                    Err(err) => return reject(operation_id, ErrorCode::HardwareReadFailed, err.to_string(), HardwareMutation::NoMutation),
                };
                let journal = self.journal.lock().await;
                if let Err(err) = journal.write(&JournalEntry {
                    operation_id: operation_id.clone(),
                    before_wire_mode: before_wire,
                    target_wire_mode: target_wire,
                    committed: false,
                }) {
                    return reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::NoMutation);
                }
                match self.provider.apply_performance_mode(mode, "2026-12-28T00:00:00Z".to_owned()) {
                    Ok((evidence, _)) => {
                        *gen_guard += 1;
                        let _ = journal.write(&JournalEntry {
                            operation_id: operation_id.clone(),
                            before_wire_mode: before_wire,
                            target_wire_mode: target_wire,
                            committed: true,
                        });
                        CommandResult {
                            operation_id,
                            state: CommandState::Applied,
                            mutation: HardwareMutation::Changed,
                            error: None,
                            verified_performance_mode: None, // Matches strict C# Service semantics
                            mode_evidence: Some(evidence),
                            execution_state: Some(ControlExecutionState {
                                generation: *gen_guard,
                                hardware_epoch: 1,
                                logical_mode,
                                native_mode: mode,
                                native_mode_apply_state: ApplyState::SubmittedUnverified,
                            }),
                            telemetry: None,
                        }
                    }
                    Err(HardwareError::ReadBackMismatch { .. }) => {
                        let _ = journal.clear();
                        CommandResult {
                            operation_id: operation_id.clone(),
                            state: CommandState::RolledBack,
                            mutation: HardwareMutation::Unknown,
                            error: Some(ServiceError {
                                code: ErrorCode::ReadBackMismatch,
                                operation_id,
                                is_retryable: false,
                                details: Default::default(),
                            }),
                            verified_performance_mode: None,
                            mode_evidence: None,
                            execution_state: None,
                            telemetry: None,
                        }
                    }
                    Err(err) => reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::Unknown),
                }
            }
            HardwareCommand::ApplyTurboBranch { operation_id, .. } => {
                // Next milestone: port full TurboBranchLease + EC/SMU/Fan coordination.
                let mut gen_guard = self.generation.lock().await;
                let mode = PerformanceMode::Turbo;
                match self.provider.apply_performance_mode(mode, "2026-12-28T00:00:00Z".to_owned()) {
                    Ok((evidence, _)) => {
                        *gen_guard += 1;
                        CommandResult {
                            operation_id,
                            state: CommandState::Applied,
                            mutation: HardwareMutation::Changed,
                            error: None,
                            verified_performance_mode: None,
                            mode_evidence: Some(evidence),
                            execution_state: Some(ControlExecutionState {
                                generation: *gen_guard,
                                hardware_epoch: 1,
                                logical_mode: ControlModeId::Turbo,
                                native_mode: mode,
                                native_mode_apply_state: ApplyState::SubmittedUnverified,
                            }),
                            telemetry: None,
                        }
                    }
                    Err(err) => reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::Unknown),
                }
            }
        }
    }
}

fn reject(operation_id: String, code: ErrorCode, reason: String, mutation: HardwareMutation) -> CommandResult {
    let mut details = std::collections::BTreeMap::new();
    details.insert("reason".to_owned(), reason);
    CommandResult {
        operation_id: operation_id.clone(),
        state: CommandState::Rejected,
        mutation,
        error: Some(ServiceError {
            code,
            operation_id,
            is_retryable: false,
            details,
        }),
        verified_performance_mode: None,
        mode_evidence: None,
        execution_state: None,
        telemetry: None,
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use jiaolong_contracts::TelemetrySnapshot;
    use std::sync::Mutex as StdMutex;

    struct MockProvider {
        wire: StdMutex<u8>,
        mismatch: bool,
    }

    impl HardwareProvider for MockProvider {
        fn read_performance_mode_byte(&self) -> Result<u8, HardwareError> {
            Ok(*self.wire.lock().unwrap())
        }
        fn write_performance_mode_byte(&self, value: u8) -> Result<(), HardwareError> {
            let mut g = self.wire.lock().unwrap();
            *g = if self.mismatch && value == 1 { 2 } else { value };
            Ok(())
        }
        fn read_telemetry(&self) -> Result<TelemetrySnapshot, HardwareError> {
            Ok(TelemetrySnapshot {
                captured_at_utc: "2026-12-28T00:00:00Z".to_owned(),
                cpu_temp_c: Some(48.0),
                cpu_usage_percent: Some(9.5),
                gpu_temp_c: Some(40.0),
                gpu_usage_percent: Some(3.0),
                cpu_fan_rpm: Some(1650),
                gpu_fan_rpm: Some(1700),
                ac_power_connected: Some(true),
            })
        }
    }

    #[tokio::test]
    async fn serialized_mode_switch_records_wal_and_interface_acknowledgment() {
        let dir = tempfile::tempdir().unwrap();
        let hw = Arc::new(MockProvider { wire: StdMutex::new(0), mismatch: false });
        let journal_path = dir.path().join("control-wal.json");
        let runtime = ServiceRuntime::new(hw.clone(), WalJournal::new(&journal_path));

        let res = runtime
            .execute(HardwareCommand::SetPerformanceMode {
                operation_id: "op-mode-1".to_owned(),
                logical_mode: ControlModeId::Custom3,
                mode: PerformanceMode::Turbo,
            })
            .await;

        assert_eq!(res.state, CommandState::Applied);
        assert_eq!(res.mutation, HardwareMutation::Changed);
        assert_eq!(res.mode_evidence.unwrap().verification_level, "InterfaceAcknowledged");
        let exec = res.execution_state.unwrap();
        assert_eq!(exec.logical_mode, ControlModeId::Custom3);
        assert_eq!(exec.native_mode, PerformanceMode::Turbo);
        assert_eq!(exec.generation, 1);
        assert_eq!(hw.read_performance_mode_byte().unwrap(), 1);
        assert!(WalJournal::new(journal_path).read().unwrap().unwrap().committed);
    }

    #[tokio::test]
    async fn readback_mismatch_rolls_back_and_clears_wal() {
        let dir = tempfile::tempdir().unwrap();
        let hw = Arc::new(MockProvider { wire: StdMutex::new(0), mismatch: true });
        let journal_path = dir.path().join("control-wal.json");
        let runtime = ServiceRuntime::new(hw.clone(), WalJournal::new(&journal_path));

        let res = runtime
            .execute(HardwareCommand::SetPerformanceMode {
                operation_id: "op-fail".to_owned(),
                logical_mode: ControlModeId::Turbo,
                mode: PerformanceMode::Turbo,
            })
            .await;

        assert_eq!(res.state, CommandState::RolledBack);
        assert_eq!(res.error.unwrap().code, ErrorCode::ReadBackMismatch);
        assert_eq!(hw.read_performance_mode_byte().unwrap(), 0);
        assert!(WalJournal::new(journal_path).read().unwrap().is_none());
    }
}
