use jiaolong_automation::AutomationEngine;
use jiaolong_contracts::{
    ApplyState, AutomationConfig, CommandResult, CommandState, ControlExecutionState,
    ControlModeId, ErrorCode, HardwareCommand, HardwareMutation, PerformanceMode, PresetCatalogState,
    PresetKey, ServiceError, ServiceEvent, StaticBackgroundCatalog, TurboBranchTier,
};
use jiaolong_hardware::{
    now_utc_iso_approx, AtomicJsonStore, HardwareError, HardwareProvider, JournalEntry,
    MiPerformanceModeCodec, WalJournal,
};
use std::collections::BTreeMap;
use std::path::Path;
use std::sync::Arc;
use tokio::sync::{broadcast, Mutex};

/// Serialized, crash-recoverable control coordinator powering the Rust service daemon.
pub struct ServiceCoordinator<P: HardwareProvider> {
    provider: Arc<P>,
    state: Mutex<CoordinatorState>,
    events: broadcast::Sender<ServiceEvent>,
    recovery_note: Option<String>,
}

struct CoordinatorState {
    journal: WalJournal,
    preset_store: AtomicJsonStore<PresetCatalogState>,
    automation_store: AtomicJsonStore<AutomationConfig>,
    presets: PresetCatalogState,
    automation: AutomationEngine,
    generation: u64,
    logical_mode: ControlModeId,
    native_mode: PerformanceMode,
}

impl<P: HardwareProvider> ServiceCoordinator<P> {
    pub fn open(provider: Arc<P>, data_dir: impl AsRef<Path>) -> Self {
        let dir = data_dir.as_ref();
        let journal = WalJournal::new(dir.join("control-wal.json"));
        let preset_store = AtomicJsonStore::new(dir.join("presets.json"));
        let automation_store = AtomicJsonStore::new(dir.join("automation.json"));

        // Automatic crash/reboot recovery: never trap the user in a dead safe-mode lock!
        let recovery_note = match journal.read() {
            Ok(Some(entry)) if !entry.committed => {
                let restore = provider.write_performance_mode_byte(entry.before_wire_mode);
                let _ = journal.clear();
                match restore {
                    Ok(()) => Some(format!(
                        "已自动从上次中断操作 {} 恢复到硬件模式 byte {}",
                        entry.operation_id, entry.before_wire_mode
                    )),
                    Err(err) => Some(format!(
                        "检测到中断操作 {}，尝试恢复失败（已清理锁避免进入安全模式）：{err}",
                        entry.operation_id
                    )),
                }
            }
            Ok(Some(_)) => {
                let _ = journal.clear();
                None
            }
            _ => None,
        };

        let presets = preset_store
            .read()
            .ok()
            .flatten()
            .unwrap_or_else(PresetCatalogState::built_in_defaults);

        let automation_cfg = automation_store
            .read()
            .ok()
            .flatten()
            .unwrap_or_default();

        let (events, _) = broadcast::channel(64);
        if let Some(note) = &recovery_note {
            let _ = events.send(ServiceEvent::RecoveryNotice {
                message: note.clone(),
            });
        }

        let initial_byte = provider.read_performance_mode_byte().unwrap_or(0);
        let initial_native =
            MiPerformanceModeCodec::decode(initial_byte).unwrap_or(PerformanceMode::Balanced);
        let initial_logical = match initial_native {
            PerformanceMode::Quiet => ControlModeId::Office,
            PerformanceMode::Turbo => ControlModeId::Turbo,
            _ => ControlModeId::Gaming,
        };

        Self {
            provider,
            state: Mutex::new(CoordinatorState {
                journal,
                preset_store,
                automation_store,
                presets,
                automation: AutomationEngine::new(automation_cfg),
                generation: 0,
                logical_mode: initial_logical,
                native_mode: initial_native,
            }),
            events,
            recovery_note,
        }
    }

    pub fn subscribe(&self) -> broadcast::Receiver<ServiceEvent> {
        self.events.subscribe()
    }

    pub async fn execute(&self, command: HardwareCommand) -> CommandResult {
        match command {
            HardwareCommand::Ping { operation_id } => CommandResult {
                operation_id,
                state: Some(CommandState::Applied),
                mutation: Some(HardwareMutation::NoMutation),
                recovery_note: self.recovery_note.clone(),
                ..Default::default()
            },
            HardwareCommand::GetCapabilities { operation_id } => CommandResult {
                operation_id,
                state: Some(CommandState::Applied),
                mutation: Some(HardwareMutation::NoMutation),
                capabilities: Some(self.provider.capabilities()),
                ..Default::default()
            },
            HardwareCommand::GetBackgroundCatalog { operation_id } => CommandResult {
                operation_id,
                state: Some(CommandState::Applied),
                mutation: Some(HardwareMutation::NoMutation),
                backgrounds: Some(StaticBackgroundCatalog::all()),
                ..Default::default()
            },
            HardwareCommand::GetTelemetry { operation_id } => match self.provider.read_telemetry() {
                Ok(snapshot) => {
                    let _ = self.events.send(ServiceEvent::TelemetryUpdated {
                        snapshot: snapshot.clone(),
                    });
                    let s = self.state.lock().await;
                    CommandResult {
                        operation_id,
                        state: Some(CommandState::Applied),
                        mutation: Some(HardwareMutation::NoMutation),
                        telemetry: Some(snapshot),
                        automation_status: Some(s.automation.status()),
                        ..Default::default()
                    }
                }
                Err(err) => reject(operation_id, ErrorCode::HardwareReadFailed, err.to_string(), HardwareMutation::NoMutation),
            },
            HardwareCommand::SetPerformanceMode { operation_id, logical_mode, mode } => {
                let mut s = self.state.lock().await;
                self.apply_mode_locked(&mut s, operation_id, logical_mode, mode, true, true)
            }
            HardwareCommand::ApplyTurboBranch { operation_id, tier } => {
                let mut s = self.state.lock().await;
                let slot = match tier {
                    TurboBranchTier::Quiet => 1,
                    TurboBranchTier::Standard => 2,
                    TurboBranchTier::Extreme => 3,
                };
                if let Some(preset) = s
                    .presets
                    .get(PresetKey {
                        mode: ControlModeId::Turbo,
                        slot,
                    })
                    .cloned()
                {
                    let _ = self.provider.apply_cpu_tuning(&preset.cpu);
                    let _ = self.provider.apply_gpu_tuning(&preset.gpu);
                    let _ = self.provider.apply_fan_plan(&preset.fan);
                }
                self.apply_mode_locked(
                    &mut s,
                    operation_id,
                    ControlModeId::Turbo,
                    PerformanceMode::Turbo,
                    true,
                    false,
                )
            }
            HardwareCommand::SetStrongCooling { operation_id, enabled } => {
                let mut s = self.state.lock().await;
                match self.provider.set_strong_cooling(enabled) {
                    Ok(()) => {
                        s.generation += 1;
                        s.automation.mark_manual_override(enabled);
                        let exec = self.exec_state(&s, ApplyState::Confirmed);
                        CommandResult {
                            operation_id,
                            state: Some(CommandState::Applied),
                            mutation: Some(HardwareMutation::Changed),
                            execution_state: Some(exec),
                            quick_settings: self.provider.read_quick_settings().ok(),
                            ..Default::default()
                        }
                    }
                    Err(err) => reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::Unknown),
                }
            }
            HardwareCommand::ApplyFanPlan { operation_id, plan } => {
                if let Err(err) = plan.validate() {
                    return reject(operation_id, ErrorCode::ValidationFailed, err.to_string(), HardwareMutation::NoMutation);
                }
                match self.provider.apply_fan_plan(&plan) {
                    Ok(()) => CommandResult {
                        operation_id,
                        state: Some(CommandState::Applied),
                        mutation: Some(HardwareMutation::Changed),
                        ..Default::default()
                    },
                    Err(err) => reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::Unknown),
                }
            }
            HardwareCommand::ApplyCpuTuning { operation_id, plan } => {
                if let Err(err) = plan.validate() {
                    return reject(operation_id, ErrorCode::ValidationFailed, err.to_string(), HardwareMutation::NoMutation);
                }
                match self.provider.apply_cpu_tuning(&plan) {
                    Ok(()) => CommandResult {
                        operation_id,
                        state: Some(CommandState::Applied),
                        mutation: Some(HardwareMutation::Changed),
                        ..Default::default()
                    },
                    Err(err) => reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::Unknown),
                }
            }
            HardwareCommand::ApplyGpuTuning { operation_id, plan } => {
                if let Err(err) = plan.validate() {
                    return reject(operation_id, ErrorCode::ValidationFailed, err.to_string(), HardwareMutation::NoMutation);
                }
                match self.provider.apply_gpu_tuning(&plan) {
                    Ok(()) => CommandResult {
                        operation_id,
                        state: Some(CommandState::Applied),
                        mutation: Some(HardwareMutation::Changed),
                        ..Default::default()
                    },
                    Err(err) => reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::Unknown),
                }
            }
            HardwareCommand::ApplyLighting { operation_id, plan } => {
                if let Err(err) = plan.validate() {
                    return reject(operation_id, ErrorCode::ValidationFailed, err.to_string(), HardwareMutation::NoMutation);
                }
                match self.provider.apply_lighting(&plan) {
                    Ok(()) => CommandResult {
                        operation_id,
                        state: Some(CommandState::Applied),
                        mutation: Some(HardwareMutation::Changed),
                        quick_settings: self.provider.read_quick_settings().ok(),
                        ..Default::default()
                    },
                    Err(err) => reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::Unknown),
                }
            }
            HardwareCommand::SetQuickSetting { operation_id, key, enabled } => {
                match self.provider.set_quick_setting(key, enabled) {
                    Ok(()) => {
                        if key == jiaolong_contracts::QuickSettingKey::AutoSchedule {
                            let mut s = self.state.lock().await;
                            let mut cfg = s.automation.config().clone();
                            cfg.enabled = enabled;
                            s.automation.set_config(cfg.clone());
                            let _ = s.automation_store.write(&cfg);
                            let _ = self.events.send(ServiceEvent::AutomationUpdated {
                                status: s.automation.status(),
                            });
                        }
                        CommandResult {
                            operation_id,
                            state: Some(CommandState::Applied),
                            mutation: Some(HardwareMutation::Changed),
                            quick_settings: self.provider.read_quick_settings().ok(),
                            ..Default::default()
                        }
                    }
                    Err(err) => reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::Unknown),
                }
            }
            HardwareCommand::GetQuickSettings { operation_id } => match self.provider.read_quick_settings() {
                Ok(qs) => CommandResult {
                    operation_id,
                    state: Some(CommandState::Applied),
                    mutation: Some(HardwareMutation::NoMutation),
                    quick_settings: Some(qs),
                    ..Default::default()
                },
                Err(err) => reject(operation_id, ErrorCode::HardwareReadFailed, err.to_string(), HardwareMutation::NoMutation),
            },
            HardwareCommand::GetPresetCatalog { operation_id } => {
                let s = self.state.lock().await;
                CommandResult {
                    operation_id,
                    state: Some(CommandState::Applied),
                    mutation: Some(HardwareMutation::NoMutation),
                    preset_catalog: Some(s.presets.clone()),
                    ..Default::default()
                }
            }
            HardwareCommand::SavePreset { operation_id, preset } => {
                let mut s = self.state.lock().await;
                if let Err(err) = s.presets.upsert(preset) {
                    return reject(operation_id, ErrorCode::ValidationFailed, err.to_string(), HardwareMutation::NoMutation);
                }
                if let Err(err) = s.preset_store.write(&s.presets) {
                    return reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::Unknown);
                }
                CommandResult {
                    operation_id,
                    state: Some(CommandState::Applied),
                    mutation: Some(HardwareMutation::NoMutation),
                    preset_catalog: Some(s.presets.clone()),
                    ..Default::default()
                }
            }
            HardwareCommand::GetAutomationConfig { operation_id } => {
                let s = self.state.lock().await;
                CommandResult {
                    operation_id,
                    state: Some(CommandState::Applied),
                    mutation: Some(HardwareMutation::NoMutation),
                    automation_config: Some(s.automation.config().clone()),
                    automation_status: Some(s.automation.status()),
                    ..Default::default()
                }
            }
            HardwareCommand::UpdateAutomationConfig { operation_id, config } => {
                let mut s = self.state.lock().await;
                s.automation.set_config(config.clone());
                let _ = s.automation_store.write(&config);
                let status = s.automation.status();
                let _ = self.events.send(ServiceEvent::AutomationUpdated {
                    status: status.clone(),
                });
                CommandResult {
                    operation_id,
                    state: Some(CommandState::Applied),
                    mutation: Some(HardwareMutation::NoMutation),
                    automation_config: Some(config),
                    automation_status: Some(status),
                    ..Default::default()
                }
            }
            HardwareCommand::ReleaseManualOverride { operation_id } => {
                let mut s = self.state.lock().await;
                s.automation.mark_manual_override(false);
                let status = s.automation.status();
                let _ = self.events.send(ServiceEvent::AutomationUpdated {
                    status: status.clone(),
                });
                CommandResult {
                    operation_id,
                    state: Some(CommandState::Applied),
                    mutation: Some(HardwareMutation::NoMutation),
                    automation_status: Some(status),
                    ..Default::default()
                }
            }
        }
    }

    fn apply_mode_locked(
        &self,
        s: &mut CoordinatorState,
        operation_id: String,
        logical_mode: ControlModeId,
        mode: PerformanceMode,
        manual: bool,
        apply_default_preset: bool,
    ) -> CommandResult {
        let Some(target_wire) = MiPerformanceModeCodec::try_encode(mode) else {
            return reject(operation_id, ErrorCode::ValidationFailed, "invalid hardware mode".to_owned(), HardwareMutation::NoMutation);
        };
        let before_wire = match self.provider.read_performance_mode_byte() {
            Ok(v) => v,
            Err(err) => return reject(operation_id, ErrorCode::HardwareReadFailed, err.to_string(), HardwareMutation::NoMutation),
        };
        if let Err(err) = s.journal.write(&JournalEntry {
            operation_id: operation_id.clone(),
            before_wire_mode: before_wire,
            target_wire_mode: target_wire,
            committed: false,
        }) {
            return reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::NoMutation);
        }

        // Apply matching custom slot preset out-of-the-box so every mode works immediately.
        if apply_default_preset {
            if let Some(preset) = s
                .presets
                .get(PresetKey {
                    mode: logical_mode,
                    slot: logical_mode.default_slot(),
                })
                .cloned()
            {
                let _ = self.provider.apply_cpu_tuning(&preset.cpu);
                let _ = self.provider.apply_gpu_tuning(&preset.gpu);
            }
        }

        match self.provider.apply_performance_mode(mode, now_utc_iso_approx()) {
            Ok((evidence, _)) => {
                s.generation += 1;
                s.logical_mode = logical_mode;
                s.native_mode = mode;
                if manual {
                    s.automation.mark_manual_override(true);
                }
                let _ = s.journal.write(&JournalEntry {
                    operation_id: operation_id.clone(),
                    before_wire_mode: before_wire,
                    target_wire_mode: target_wire,
                    committed: true,
                });
                let _ = self.events.send(ServiceEvent::ModeChanged {
                    logical_mode,
                    native_mode: mode,
                });
                CommandResult {
                    operation_id,
                    state: Some(CommandState::Applied),
                    mutation: Some(HardwareMutation::Changed),
                    mode_evidence: Some(evidence),
                    execution_state: Some(self.exec_state(s, ApplyState::SubmittedUnverified)),
                    automation_status: Some(s.automation.status()),
                    ..Default::default()
                }
            }
            Err(HardwareError::ReadBackMismatch { .. }) => {
                let _ = s.journal.clear();
                CommandResult {
                    operation_id: operation_id.clone(),
                    state: Some(CommandState::RolledBack),
                    mutation: Some(HardwareMutation::Unknown),
                    error: Some(ServiceError {
                        code: ErrorCode::ReadBackMismatch,
                        operation_id,
                        is_retryable: false,
                        details: BTreeMap::new(),
                    }),
                    ..Default::default()
                }
            }
            Err(err) => reject(operation_id, ErrorCode::HardwareWriteFailed, err.to_string(), HardwareMutation::Unknown),
        }
    }

    fn exec_state(&self, s: &CoordinatorState, apply_state: ApplyState) -> ControlExecutionState {
        ControlExecutionState {
            generation: s.generation,
            hardware_epoch: 1,
            logical_mode: s.logical_mode,
            native_mode: s.native_mode,
            native_mode_apply_state: apply_state,
            strong_cooling_active: self.provider.read_strong_cooling().unwrap_or(false),
        }
    }
}

fn reject(
    operation_id: String,
    code: ErrorCode,
    reason: String,
    mutation: HardwareMutation,
) -> CommandResult {
    let mut details = BTreeMap::new();
    details.insert("reason".to_owned(), reason);
    CommandResult {
        operation_id: operation_id.clone(),
        state: Some(CommandState::Rejected),
        mutation: Some(mutation),
        error: Some(ServiceError {
            code,
            operation_id,
            is_retryable: false,
            details,
        }),
        ..Default::default()
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use jiaolong_contracts::FanPlan;
    use jiaolong_hardware::MockHardwareProvider;

    #[tokio::test]
    async fn startup_recovers_uncommitted_wal_without_locking_app() {
        let dir = tempfile::tempdir().unwrap();
        let wal = WalJournal::new(dir.path().join("control-wal.json"));
        wal.write(&JournalEntry {
            operation_id: "crashed-op".to_owned(),
            before_wire_mode: 2, // Quiet
            target_wire_mode: 1, // Turbo
            committed: false,
        })
        .unwrap();

        let hw = Arc::new(MockHardwareProvider::default());
        hw.write_performance_mode_byte(1).unwrap();
        let coord = ServiceCoordinator::open(hw.clone(), dir.path());

        assert_eq!(hw.read_performance_mode_byte().unwrap(), 2);
        assert!(wal.read().unwrap().is_none());
        let ping = coord
            .execute(HardwareCommand::Ping {
                operation_id: "p1".to_owned(),
            })
            .await;
        assert!(ping.recovery_note.unwrap().contains("crashed-op"));
    }

    #[tokio::test]
    async fn full_mode_turbo_strong_cooling_and_preset_persistence_work() {
        let dir = tempfile::tempdir().unwrap();
        let hw = Arc::new(MockHardwareProvider::default());
        let coord = ServiceCoordinator::open(hw.clone(), dir.path());

        let r_c3 = coord
            .execute(HardwareCommand::SetPerformanceMode {
                operation_id: "op-c3".to_owned(),
                logical_mode: ControlModeId::Custom3,
                mode: PerformanceMode::Turbo,
            })
            .await;
        assert_eq!(r_c3.state, Some(CommandState::Applied));
        assert_eq!(r_c3.execution_state.unwrap().logical_mode, ControlModeId::Custom3);
        assert_eq!(hw.applied_cpu_plan().unwrap().spl_watts, 115);

        let r_tq = coord
            .execute(HardwareCommand::ApplyTurboBranch {
                operation_id: "op-tq".to_owned(),
                tier: TurboBranchTier::Quiet,
            })
            .await;
        assert_eq!(r_tq.state, Some(CommandState::Applied));
        assert_eq!(hw.applied_cpu_plan().unwrap().spl_watts, 95);

        let r_cool = coord
            .execute(HardwareCommand::SetStrongCooling {
                operation_id: "op-sc".to_owned(),
                enabled: true,
            })
            .await;
        assert_eq!(r_cool.state, Some(CommandState::Applied));
        assert_eq!(hw.read_strong_cooling().unwrap(), true);

        let fan_res = coord
            .execute(HardwareCommand::ApplyFanPlan {
                operation_id: "op-fan".to_owned(),
                plan: FanPlan {
                    mode: jiaolong_contracts::FanControlMode::Curve,
                    fixed_duty_percent: 60,
                    max_rpm: None,
                    fixed_rpm: None,
                    cpu_curve: FanPlan::recommended_curve(5),
                    gpu_curve: FanPlan::recommended_curve(5),
                },
            })
            .await;
        assert_eq!(fan_res.state, Some(CommandState::Applied));
        assert!(hw.applied_fan_plan().is_some());
    }

    #[tokio::test]
    async fn readback_mismatch_rolls_back_and_clears_wal() {
        let dir = tempfile::tempdir().unwrap();
        let hw = Arc::new(MockHardwareProvider::new(true));
        let coord = ServiceCoordinator::open(hw.clone(), dir.path());

        let res = coord
            .execute(HardwareCommand::SetPerformanceMode {
                operation_id: "op-bad".to_owned(),
                logical_mode: ControlModeId::Turbo,
                mode: PerformanceMode::Turbo,
            })
            .await;
        assert_eq!(res.state, Some(CommandState::RolledBack));
        assert_eq!(res.error.unwrap().code, ErrorCode::ReadBackMismatch);
        assert_eq!(hw.read_performance_mode_byte().unwrap(), 0);
        assert!(WalJournal::new(dir.path().join("control-wal.json")).read().unwrap().is_none());
    }
}
