mod service_ipc;
mod win_system;

use jiaolong_contracts::{
    AutomationConfig, AutomationStatus, BackgroundAssetDescriptor, ControlModeId, CpuTuningPlan,
    FanControlMode, FanPlan, GpuTuningPlan, HardwareCommand, KeyboardLightingPlan, ModePreset,
    MuxMode, PresetCatalogState, QuickSettingKey, QuickSettingsState, StaticBackgroundCatalog,
    TelemetrySnapshot, TurboBranchTier,
};
use jiaolong_hardware::{MockHardwareProvider, WindowsReadOnlyTelemetryReader};
use jiaolong_service::ServiceCoordinator;
use serde::Serialize;
use service_ipc::{
    apply_quick_settings_overlay, control_mode_from_perf, LiveCpuReadback, LiveGpuReadback,
    ServiceDeviceState, ServiceIpcClient,
};
use std::path::PathBuf;
use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};
use tauri::{
    image::Image,
    menu::{Menu, MenuItem, PredefinedMenuItem},
    tray::{MouseButton, MouseButtonState, TrayIconBuilder, TrayIconEvent},
    AppHandle, Emitter, Manager, PhysicalPosition, State, WebviewUrl, WebviewWindowBuilder,
    WindowEvent,
};
use win_system::{
    get_windows_power_mode, list_supported_refresh_rates, load_app_settings, read_battery_health,
    save_app_settings, set_autostart, set_display_refresh_rate as win_set_refresh_rate,
    set_windows_power_mode as win_set_power_mode, turn_off_display_native, AppSettings,
};

const ICON_OFFICE: &[u8] = include_bytes!("../icons/mode-office.png");
const ICON_GAMING: &[u8] = include_bytes!("../icons/mode-gaming.png");
const ICON_TURBO: &[u8] = include_bytes!("../icons/mode-turbo.png");
const ICON_CUSTOM1: &[u8] = include_bytes!("../icons/mode-custom1.png");
const ICON_CUSTOM2: &[u8] = include_bytes!("../icons/mode-custom2.png");
const ICON_CUSTOM3: &[u8] = include_bytes!("../icons/mode-custom3.png");

fn mode_icon_bytes(mode: ControlModeId) -> &'static [u8] {
    match mode {
        ControlModeId::Office => ICON_OFFICE,
        ControlModeId::Gaming => ICON_GAMING,
        ControlModeId::Turbo => ICON_TURBO,
        ControlModeId::Custom1 => ICON_CUSTOM1,
        ControlModeId::Custom2 => ICON_CUSTOM2,
        ControlModeId::Custom3 => ICON_CUSTOM3,
    }
}

fn apply_mode_icon(app: &AppHandle, mode: ControlModeId) {
    let Ok(img) = Image::from_bytes(mode_icon_bytes(mode)) else {
        return;
    };
    if let Some(win) = app.get_webview_window("main") {
        let _ = win.set_icon(img.clone());
    }
    if let Some(tray) = app.tray_by_id("xisura-tray") {
        let _ = tray.set_icon(Some(img));
        let _ = tray.set_tooltip(Some(format!("XISURA 蛟龙控制台 · {}", mode.display_name())));
    }
}

fn notify_state_changed(app: &AppHandle) {
    let _ = app.emit("xisura-state-changed", ());
}

fn backend_mode_label(connected: bool) -> String {
    if connected {
        "JiaolongControlService · 硬件直连".to_owned()
    } else {
        "正在连接核心服务…".to_owned()
    }
}

struct ServiceLiveCache {
    connected: bool,
    last_error: Option<String>,
    board_product: Option<String>,
    bios_version: Option<String>,
    cpu_model: Option<String>,
    gpu_name: Option<String>,
    current_mux: MuxMode,
    cpu_readback: Option<LiveCpuReadback>,
    gpu_readback: Option<LiveGpuReadback>,
    last_snapshot: Option<TelemetrySnapshot>,
    battery_health: Option<(Instant, Option<(f64, u64, u64)>)>,
    last_ac_state: Option<bool>,
}

struct AppBackend {
    coord: Arc<ServiceCoordinator<MockHardwareProvider>>,
    live_ro: Arc<WindowsReadOnlyTelemetryReader>,
    service_ipc: Arc<ServiceIpcClient>,
    runtime_state: Mutex<UiRuntimeState>,
    app_settings: Mutex<AppSettings>,
    live_cache: Mutex<ServiceLiveCache>,
}

struct UiRuntimeState {
    active_mode: ControlModeId,
    active_preset_slot: u8,
    turbo_tier: TurboBranchTier,
    strong_cooling: bool,
    active_fan_plan: FanPlan,
    recovery_note: Option<String>,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
struct BootstrapPayload {
    active_mode: ControlModeId,
    active_preset_slot: u8,
    turbo_tier: TurboBranchTier,
    strong_cooling_active: bool,
    active_fan_plan: FanPlan,
    telemetry: TelemetrySnapshot,
    quick_settings: QuickSettingsState,
    preset_catalog: PresetCatalogState,
    automation_config: AutomationConfig,
    automation_status: AutomationStatus,
    backgrounds: Vec<BackgroundAssetDescriptor>,
    recovery_note: Option<String>,
    app_version: String,
    backend_mode: String,
    service_connected: bool,
    service_error: Option<String>,
    board_product: Option<String>,
    bios_version: Option<String>,
    current_mux_mode: MuxMode,
    cpu_readback: Option<LiveCpuReadback>,
    gpu_readback: Option<LiveGpuReadback>,
    supported_refresh_rates: Vec<u32>,
    windows_power_mode: String,
    app_settings: AppSettings,
}

fn app_data_dir() -> PathBuf {
    std::env::var_os("LOCALAPPDATA")
        .map(PathBuf::from)
        .unwrap_or_else(std::env::temp_dir)
        .join("XisuraRustDev")
}

fn get_cached_battery_health(backend: &AppBackend) -> Option<(f64, u64, u64)> {
    {
        let cache = backend.live_cache.lock().unwrap();
        if let Some((ts, val)) = cache.battery_health {
            if ts.elapsed() < Duration::from_secs(60) {
                return val;
            }
        }
    }
    let val = read_battery_health();
    backend.live_cache.lock().unwrap().battery_health = Some((Instant::now(), val));
    val
}

fn merged_telemetry(backend: &AppBackend) -> TelemetrySnapshot {
    let mut snap = backend.live_ro.read_snapshot().unwrap_or_default();
    let (svc_snap, cpu_model, gpu_name, active_mode, strong_cooling, active_fan_plan) = {
        let lc = backend.live_cache.lock().unwrap();
        let rt = backend.runtime_state.lock().unwrap();
        (
            lc.last_snapshot.clone(),
            lc.cpu_model.clone(),
            lc.gpu_name.clone(),
            rt.active_mode,
            rt.strong_cooling,
            rt.active_fan_plan.clone(),
        )
    };
    if cpu_model.is_some() {
        snap.cpu_name = cpu_model;
    }
    if gpu_name.is_some() {
        snap.gpu_name = gpu_name;
    }

    if let Some(svc) = svc_snap {
        if svc.cpu_temp_c.is_some() {
            snap.cpu_temp_c = svc.cpu_temp_c;
        }
        if svc.cpu_package_power_w.is_some() {
            snap.cpu_package_power_w = svc.cpu_package_power_w;
        }
        if svc.cpu_usage_percent.is_some() {
            snap.cpu_usage_percent = svc.cpu_usage_percent;
        }
        if svc.cpu_freq_mhz.is_some() {
            snap.cpu_freq_mhz = svc.cpu_freq_mhz;
        }
        if svc.gpu_temp_c.is_some() {
            snap.gpu_temp_c = svc.gpu_temp_c;
        }
        if svc.gpu_usage_percent.is_some() {
            snap.gpu_usage_percent = svc.gpu_usage_percent;
        }
        if svc.gpu_power_w.is_some() {
            snap.gpu_power_w = svc.gpu_power_w;
        }
        if svc.gpu_vram_used_mb.is_some() {
            snap.gpu_vram_used_mb = svc.gpu_vram_used_mb;
        }
        if svc.gpu_vram_total_mb.is_some() {
            snap.gpu_vram_total_mb = svc.gpu_vram_total_mb;
        }
        if svc.gpu_core_clock_mhz.is_some() {
            snap.gpu_core_clock_mhz = svc.gpu_core_clock_mhz;
        }
        if svc.gpu_voltage_mv.is_some() {
            snap.gpu_voltage_mv = svc.gpu_voltage_mv;
        }
        if svc.gpu_pstate.is_some() {
            snap.gpu_pstate = svc.gpu_pstate;
        }
        if svc.ram_used_mb.is_some() {
            snap.ram_used_mb = svc.ram_used_mb;
        }
        if svc.ram_total_mb.is_some() {
            snap.ram_total_mb = svc.ram_total_mb;
        }
        if svc.system_drive_used_gb.is_some() {
            snap.system_drive_used_gb = svc.system_drive_used_gb;
        }
        if svc.system_drive_total_gb.is_some() {
            snap.system_drive_total_gb = svc.system_drive_total_gb;
        }
        if svc.all_drives_used_gb.is_some() {
            snap.all_drives_used_gb = svc.all_drives_used_gb;
        }
        if svc.all_drives_total_gb.is_some() {
            snap.all_drives_total_gb = svc.all_drives_total_gb;
        }
        if svc.disk_usage_percent.is_some() {
            snap.disk_usage_percent = svc.disk_usage_percent;
        }
        if svc.cpu_fan_rpm.is_some() {
            snap.cpu_fan_rpm = svc.cpu_fan_rpm;
        }
        if svc.gpu_fan_rpm.is_some() {
            snap.gpu_fan_rpm = svc.gpu_fan_rpm;
        }
        if svc.ac_power_connected.is_some() {
            snap.ac_power_connected = svc.ac_power_connected;
        }
        if svc.battery_percent.is_some() {
            snap.battery_percent = svc.battery_percent;
        }
    }

    if let Some((pct, design, full)) = get_cached_battery_health(backend) {
        snap.battery_health_percent = Some(pct);
        snap.battery_design_mwh = Some(design);
        snap.battery_full_mwh = Some(full);
    }

    snap.active_mode = Some(active_mode);
    snap.strong_cooling_active = Some(strong_cooling);
    if !strong_cooling && active_fan_plan.mode == FanControlMode::Fixed && snap.cpu_fan_rpm.is_none()
    {
        if let Some(rpm) = active_fan_plan.fixed_rpm {
            snap.cpu_fan_rpm = Some(rpm.into());
            if snap.gpu_fan_rpm.is_none() {
                snap.gpu_fan_rpm = Some(rpm.into());
            }
        }
    }
    snap
}

fn sync_device_state_into_cache(backend: &AppBackend, ds: ServiceDeviceState) -> Option<ControlModeId> {
    let mut lc = backend.live_cache.lock().unwrap();
    lc.connected = true;
    lc.last_error = None;
    if ds.board_product.is_some() {
        lc.board_product = ds.board_product;
    }
    if ds.bios_version.is_some() {
        lc.bios_version = ds.bios_version;
    }
    if ds.cpu_model.is_some() {
        lc.cpu_model = ds.cpu_model;
    }
    if ds.gpu_name.is_some() {
        lc.gpu_name = ds.gpu_name;
    }
    if let Some(mux) = ds.mux_mode {
        lc.current_mux = mux;
    }
    if ds.cpu_tuning.is_some() {
        lc.cpu_readback = ds.cpu_tuning;
    }
    if ds.gpu_limits.is_some() {
        lc.gpu_readback = ds.gpu_limits;
    }
    if let Some(tel) = ds.telemetry {
        lc.last_ac_state = tel.ac_power_connected;
        lc.last_snapshot = Some(tel);
    }
    drop(lc);

    let mut rt = backend.runtime_state.lock().unwrap();
    let prev_mode = rt.active_mode;
    if let Some(perf) = ds.performance_mode {
        rt.active_mode = control_mode_from_perf(perf, rt.active_mode);
    }
    if let Some(sc) = ds.strong_cooling {
        rt.strong_cooling = sc;
        if sc {
            rt.active_fan_plan.mode = FanControlMode::StrongCooling;
        } else if rt.active_fan_plan.mode == FanControlMode::StrongCooling {
            rt.active_fan_plan.mode = FanControlMode::Auto;
        }
    }
    (rt.active_mode != prev_mode).then_some(rt.active_mode)
}

async fn refresh_service_state(backend: &Arc<AppBackend>, force_reconnect: bool) -> Vec<(QuickSettingKey, bool)> {
    let ipc = Arc::clone(&backend.service_ipc);
    let res = tokio::task::spawn_blocking(move || {
        if force_reconnect {
            ipc.reconnect()?;
        }
        ipc.get_device_state()
    })
    .await;

    match res {
        Ok(Ok(ds)) => {
            let qs_pairs = ds.quick_settings.clone();
            sync_device_state_into_cache(backend, ds);
            qs_pairs
        }
        Ok(Err(err)) => {
            let mut lc = backend.live_cache.lock().unwrap();
            lc.connected = false;
            lc.last_error = Some(err);
            Vec::new()
        }
        Err(join_err) => {
            let mut lc = backend.live_cache.lock().unwrap();
            lc.connected = false;
            lc.last_error = Some(format!("服务状态任务异常: {join_err}"));
            Vec::new()
        }
    }
}

fn is_service_connected(backend: &AppBackend) -> bool {
    backend.live_cache.lock().unwrap().connected
}

async fn build_bootstrap_payload(backend: &Arc<AppBackend>, force_reconnect: bool) -> Result<BootstrapPayload, String> {
    let qs_pairs = refresh_service_state(backend, force_reconnect).await;
    let ping = backend
        .coord
        .execute(HardwareCommand::Ping {
            operation_id: "boot-ping".into(),
        })
        .await;
    let mut qs = backend
        .coord
        .execute(HardwareCommand::GetQuickSettings {
            operation_id: "boot-qs".into(),
        })
        .await
        .quick_settings
        .unwrap_or_else(QuickSettingsState::default_state);
    apply_quick_settings_overlay(&mut qs, &qs_pairs);

    let mut presets = backend
        .coord
        .execute(HardwareCommand::GetPresetCatalog {
            operation_id: "boot-presets".into(),
        })
        .await
        .preset_catalog
        .unwrap_or_else(PresetCatalogState::built_in_defaults);
    let built_in = PresetCatalogState::built_in_defaults();
    for (k, v) in built_in.presets {
        presets.presets.entry(k).or_insert(v);
    }
    let auto_res = backend
        .coord
        .execute(HardwareCommand::GetAutomationConfig {
            operation_id: "boot-auto".into(),
        })
        .await;

    let (active_mode, active_preset_slot, turbo_tier, strong_cooling_active, active_fan_plan, rt_recovery) = {
        let rt = backend.runtime_state.lock().unwrap();
        (
            rt.active_mode,
            rt.active_preset_slot,
            rt.turbo_tier,
            rt.strong_cooling,
            rt.active_fan_plan.clone(),
            rt.recovery_note.clone(),
        )
    };
    let (service_connected, service_error, board_product, bios_version, current_mux_mode, cpu_readback, gpu_readback) = {
        let lc = backend.live_cache.lock().unwrap();
        (
            lc.connected,
            lc.last_error.clone(),
            lc.board_product.clone(),
            lc.bios_version.clone(),
            lc.current_mux,
            lc.cpu_readback.clone(),
            lc.gpu_readback.clone(),
        )
    };
    let app_settings = backend.app_settings.lock().unwrap().clone();
    let telemetry = merged_telemetry(backend);
    let supported_refresh_rates = list_supported_refresh_rates();
    let windows_power_mode = get_windows_power_mode();

    Ok(BootstrapPayload {
        active_mode,
        active_preset_slot,
        turbo_tier,
        strong_cooling_active,
        active_fan_plan,
        telemetry,
        quick_settings: qs,
        preset_catalog: presets,
        automation_config: auto_res.automation_config.unwrap_or_default(),
        automation_status: auto_res.automation_status.unwrap_or(AutomationStatus {
            enabled: false,
            strategy: jiaolong_contracts::AutomationStrategy::Balanced,
            manual_override_active: false,
            last_decision: None,
        }),
        backgrounds: StaticBackgroundCatalog::all(),
        recovery_note: ping.recovery_note.or(rt_recovery),
        app_version: env!("CARGO_PKG_VERSION").to_owned(),
        backend_mode: backend_mode_label(service_connected),
        service_connected,
        service_error,
        board_product,
        bios_version,
        current_mux_mode,
        cpu_readback,
        gpu_readback,
        supported_refresh_rates,
        windows_power_mode,
        app_settings,
    })
}

async fn run_ipc_cmd<F>(backend: &Arc<AppBackend>, f: F) -> Result<(), String>
where
    F: FnOnce(&ServiceIpcClient) -> Result<(), String> + Send + 'static,
{
    let ipc = Arc::clone(&backend.service_ipc);
    match tokio::task::spawn_blocking(move || f(&ipc)).await {
        Ok(Ok(())) => {
            let mut lc = backend.live_cache.lock().unwrap();
            lc.connected = true;
            lc.last_error = None;
            Ok(())
        }
        Ok(Err(err)) => Err(err),
        Err(join_err) => Err(format!("异步调用异常: {join_err}")),
    }
}

#[tauri::command]
async fn get_bootstrap(backend: State<'_, Arc<AppBackend>>) -> Result<BootstrapPayload, String> {
    build_bootstrap_payload(backend.inner(), false).await
}

#[tauri::command]
async fn reconnect_service(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
) -> Result<BootstrapPayload, String> {
    let payload = build_bootstrap_payload(backend.inner(), true).await?;
    apply_mode_icon(&app, payload.active_mode);
    notify_state_changed(&app);
    Ok(payload)
}

#[tauri::command]
async fn get_telemetry(backend: State<'_, Arc<AppBackend>>) -> Result<TelemetrySnapshot, String> {
    Ok(merged_telemetry(&backend))
}

#[tauri::command]
async fn set_mode(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    logical_mode: ControlModeId,
) -> Result<(), String> {
    let hw = logical_mode.default_hardware_mode();
    run_ipc_cmd(backend.inner(), move |ipc| ipc.set_performance_mode(hw)).await?;
    let _ = backend
        .coord
        .execute(HardwareCommand::SetPerformanceMode {
            operation_id: format!("mode-{logical_mode:?}"),
            logical_mode,
            mode: hw,
        })
        .await;
    {
        let mut rt = backend.runtime_state.lock().unwrap();
        rt.active_mode = logical_mode;
        rt.active_preset_slot = match logical_mode {
            ControlModeId::Turbo => match rt.turbo_tier {
                TurboBranchTier::Quiet => 1,
                TurboBranchTier::Standard => 2,
                TurboBranchTier::Extreme => 3,
            },
            other => other.default_slot(),
        };
    }
    apply_mode_icon(&app, logical_mode);
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn apply_preset_slot(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    mode: ControlModeId,
    slot: u8,
) -> Result<(), String> {
    let clamped_slot = slot.clamp(1, 3);
    if mode == ControlModeId::Turbo {
        let tier = match clamped_slot {
            1 => TurboBranchTier::Quiet,
            3 => TurboBranchTier::Extreme,
            _ => TurboBranchTier::Standard,
        };
        run_ipc_cmd(backend.inner(), move |ipc| ipc.apply_turbo_branch(tier)).await?;
        let _ = backend
            .coord
            .execute(HardwareCommand::ApplyTurboBranch {
                operation_id: format!("preset-turbo-{clamped_slot}"),
                tier,
            })
            .await;
        let mut rt = backend.runtime_state.lock().unwrap();
        rt.active_mode = ControlModeId::Turbo;
        rt.active_preset_slot = clamped_slot;
        rt.turbo_tier = tier;
    } else {
        let hw = mode.default_hardware_mode();
        run_ipc_cmd(backend.inner(), move |ipc| ipc.set_performance_mode(hw)).await?;
        let _ = backend
            .coord
            .execute(HardwareCommand::SetPerformanceMode {
                operation_id: format!("preset-{mode:?}-{clamped_slot}"),
                logical_mode: mode,
                mode: hw,
            })
            .await;
        let mut rt = backend.runtime_state.lock().unwrap();
        rt.active_mode = mode;
        rt.active_preset_slot = clamped_slot;
    }
    apply_mode_icon(&app, mode);
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn apply_turbo_branch(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    tier: TurboBranchTier,
) -> Result<(), String> {
    run_ipc_cmd(backend.inner(), move |ipc| ipc.apply_turbo_branch(tier)).await?;
    let _ = backend
        .coord
        .execute(HardwareCommand::ApplyTurboBranch {
            operation_id: format!("turbo-{tier:?}"),
            tier,
        })
        .await;
    {
        let mut rt = backend.runtime_state.lock().unwrap();
        rt.active_mode = ControlModeId::Turbo;
        rt.turbo_tier = tier;
        rt.active_preset_slot = match tier {
            TurboBranchTier::Quiet => 1,
            TurboBranchTier::Standard => 2,
            TurboBranchTier::Extreme => 3,
        };
    }
    apply_mode_icon(&app, ControlModeId::Turbo);
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn set_strong_cooling(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    enabled: bool,
) -> Result<(), String> {
    run_ipc_cmd(backend.inner(), move |ipc| ipc.set_strong_cooling(enabled)).await?;
    let _ = backend
        .coord
        .execute(HardwareCommand::SetStrongCooling {
            operation_id: "strong-cooling".into(),
            enabled,
        })
        .await;
    {
        let mut rt = backend.runtime_state.lock().unwrap();
        rt.strong_cooling = enabled;
        rt.active_fan_plan.mode = if enabled {
            FanControlMode::StrongCooling
        } else {
            FanControlMode::Auto
        };
    }
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn apply_fan_plan(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    plan: FanPlan,
) -> Result<(), String> {
    let svc_plan = plan.clone();
    run_ipc_cmd(backend.inner(), move |ipc| ipc.apply_fan_plan(&svc_plan)).await?;
    let res = backend
        .coord
        .execute(HardwareCommand::ApplyFanPlan {
            operation_id: "fan-plan".into(),
            plan: plan.clone(),
        })
        .await;
    if let Some(err) = res.error {
        return Err(format!("{:?}", err.code));
    }
    {
        let mut rt = backend.runtime_state.lock().unwrap();
        rt.strong_cooling = plan.mode == FanControlMode::StrongCooling;
        rt.active_fan_plan = plan;
    }
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn apply_cpu_tuning(
    backend: State<'_, Arc<AppBackend>>,
    plan: CpuTuningPlan,
) -> Result<(), String> {
    let svc_plan = plan.clone();
    run_ipc_cmd(backend.inner(), move |ipc| ipc.apply_cpu_tuning(&svc_plan)).await?;
    let res = backend
        .coord
        .execute(HardwareCommand::ApplyCpuTuning {
            operation_id: "cpu-plan".into(),
            plan,
        })
        .await;
    if let Some(err) = res.error {
        return Err(format!("{:?}", err.code));
    }
    Ok(())
}

#[tauri::command]
async fn submit_cpu_smu_limit(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    field: String,
    value: i32,
) -> Result<(), String> {
    run_ipc_cmd(backend.inner(), move |ipc| {
        ipc.submit_cpu_smu_limit(&field, value)
    })
    .await?;
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn apply_advanced_cpu_limits(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    limits: serde_json::Value,
) -> Result<(), String> {
    run_ipc_cmd(backend.inner(), move |ipc| {
        ipc.apply_advanced_cpu_limits(limits)
    })
    .await?;
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn apply_gpu_tuning(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    plan: GpuTuningPlan,
) -> Result<(), String> {
    let current_mux = backend.live_cache.lock().unwrap().current_mux;
    let svc_plan = plan.clone();
    run_ipc_cmd(backend.inner(), move |ipc| {
        ipc.apply_gpu_tuning(&svc_plan, Some(current_mux))
    })
    .await?;
    backend.live_cache.lock().unwrap().current_mux = plan.mux_mode;
    let res = backend
        .coord
        .execute(HardwareCommand::ApplyGpuTuning {
            operation_id: "gpu-plan".into(),
            plan,
        })
        .await;
    if let Some(err) = res.error {
        return Err(format!("{:?}", err.code));
    }
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn set_gpu_frequency_limit(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    megahertz: Option<i32>,
) -> Result<(), String> {
    run_ipc_cmd(backend.inner(), move |ipc| {
        ipc.set_gpu_frequency_limit(megahertz)
    })
    .await?;
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn set_gpu_voltage_boost(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    expected_percent: u32,
    percent: u32,
) -> Result<(), String> {
    run_ipc_cmd(backend.inner(), move |ipc| {
        ipc.set_gpu_voltage_boost(expected_percent, percent)
    })
    .await?;
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn set_gpu_voltage_lock(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    millivolts: i32,
) -> Result<(), String> {
    run_ipc_cmd(backend.inner(), move |ipc| {
        ipc.set_gpu_voltage_lock(millivolts)
    })
    .await?;
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn reset_gpu_vf_curve(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
) -> Result<(), String> {
    run_ipc_cmd(backend.inner(), |ipc| ipc.reset_gpu_vf_curve()).await?;
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn set_mux_mode(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    mode: MuxMode,
) -> Result<(), String> {
    run_ipc_cmd(backend.inner(), move |ipc| ipc.set_mux_mode(mode)).await?;
    backend.live_cache.lock().unwrap().current_mux = mode;
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn apply_lighting(
    backend: State<'_, Arc<AppBackend>>,
    plan: KeyboardLightingPlan,
) -> Result<(), String> {
    let svc_plan = plan.clone();
    run_ipc_cmd(backend.inner(), move |ipc| ipc.apply_lighting(&svc_plan)).await?;
    let res = backend
        .coord
        .execute(HardwareCommand::ApplyLighting {
            operation_id: "lighting".into(),
            plan,
        })
        .await;
    if let Some(err) = res.error {
        return Err(format!("{:?}", err.code));
    }
    Ok(())
}

#[tauri::command]
async fn set_quick_setting(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    key: QuickSettingKey,
    enabled: bool,
) -> Result<QuickSettingsState, String> {
    if key == QuickSettingKey::HighRefresh {
        let rates = list_supported_refresh_rates();
        let target_hz = if enabled {
            rates.iter().copied().max().unwrap_or(240)
        } else {
            rates
                .iter()
                .copied()
                .min_by_key(|r| (*r as i32 - 60).abs())
                .unwrap_or(60)
        };
        let _ = win_set_refresh_rate(target_hz)?;
    }

    run_ipc_cmd(backend.inner(), move |ipc| {
        ipc.set_quick_setting(key, enabled)
    })
    .await?;
    if key == QuickSettingKey::StrongCooling {
        let mut rt = backend.runtime_state.lock().unwrap();
        rt.strong_cooling = enabled;
        rt.active_fan_plan.mode = if enabled {
            FanControlMode::StrongCooling
        } else {
            FanControlMode::Auto
        };
    }
    let res = backend
        .coord
        .execute(HardwareCommand::SetQuickSetting {
            operation_id: format!("qs-{key:?}"),
            key,
            enabled,
        })
        .await;
    notify_state_changed(&app);
    Ok(res
        .quick_settings
        .unwrap_or_else(QuickSettingsState::default_state))
}

#[tauri::command]
async fn save_preset(
    backend: State<'_, Arc<AppBackend>>,
    preset: ModePreset,
) -> Result<PresetCatalogState, String> {
    let res = backend
        .coord
        .execute(HardwareCommand::SavePreset {
            operation_id: "save-preset".into(),
            preset,
        })
        .await;
    if let Some(err) = res.error {
        return Err(format!("{:?}", err.code));
    }
    Ok(res
        .preset_catalog
        .unwrap_or_else(PresetCatalogState::built_in_defaults))
}

#[tauri::command]
async fn update_automation(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    config: AutomationConfig,
) -> Result<(), String> {
    let _ = backend
        .coord
        .execute(HardwareCommand::UpdateAutomationConfig {
            operation_id: "auto-cfg".into(),
            config,
        })
        .await;
    notify_state_changed(&app);
    Ok(())
}

#[tauri::command]
async fn release_manual_override(backend: State<'_, Arc<AppBackend>>) -> Result<(), String> {
    let _ = backend
        .coord
        .execute(HardwareCommand::ReleaseManualOverride {
            operation_id: "auto-release".into(),
        })
        .await;
    Ok(())
}

#[tauri::command]
fn get_app_settings(backend: State<'_, Arc<AppBackend>>) -> AppSettings {
    backend.app_settings.lock().unwrap().clone()
}

#[tauri::command]
fn update_app_settings(
    app: AppHandle,
    backend: State<'_, Arc<AppBackend>>,
    mut settings: AppSettings,
) -> Result<AppSettings, String> {
    let prev = backend.app_settings.lock().unwrap().clone();
    if settings.startup != prev.startup {
        set_autostart(settings.startup)?;
    }
    if settings.tray_theme != "light" {
        settings.tray_theme = "dark".to_owned();
    }
    settings.close_behavior = match settings.close_behavior.as_str() {
        "hide" => "hide".to_owned(),
        "exit" => "exit".to_owned(),
        _ => "destroy".to_owned(),
    };
    save_app_settings(&app_data_dir(), &settings)?;
    *backend.app_settings.lock().unwrap() = settings.clone();
    if settings.tray_theme != prev.tray_theme {
        let _ = app.emit("xisura-theme-changed", settings.tray_theme.clone());
    }
    Ok(settings)
}

#[tauri::command]
fn set_display_refresh_rate(app: AppHandle, hz: u32) -> Result<u32, String> {
    let chosen = win_set_refresh_rate(hz)?;
    notify_state_changed(&app);
    Ok(chosen)
}

#[tauri::command]
fn set_windows_power_mode(app: AppHandle, mode: String) -> Result<String, String> {
    let norm = win_set_power_mode(&mode)?;
    notify_state_changed(&app);
    Ok(norm)
}

#[tauri::command]
async fn turn_off_display(backend: State<'_, Arc<AppBackend>>) -> Result<(), String> {
    if is_service_connected(&backend) {
        if run_ipc_cmd(backend.inner(), |ipc| ipc.turn_off_display())
            .await
            .is_ok()
        {
            return Ok(());
        }
    }
    turn_off_display_native()
}

#[tauri::command]
fn window_minimize(app: AppHandle) {
    if let Some(win) = app.get_webview_window("main") {
        let _ = win.minimize();
    }
}

#[tauri::command]
fn window_toggle_maximize(app: AppHandle) {
    if let Some(win) = app.get_webview_window("main") {
        if win.is_maximized().unwrap_or(false) {
            let _ = win.unmaximize();
        } else {
            let _ = win.maximize();
        }
    }
}

#[tauri::command]
fn set_close_behavior(backend: State<'_, Arc<AppBackend>>, behavior: String) {
    let normalized = match behavior.as_str() {
        "hide" => "hide",
        "exit" => "exit",
        _ => "destroy",
    };
    let mut s = backend.app_settings.lock().unwrap();
    s.close_behavior = normalized.to_owned();
    let _ = save_app_settings(&app_data_dir(), &s);
}

fn detect_image_mime(bytes: &[u8]) -> Option<&'static str> {
    if bytes.starts_with(&[0xFF, 0xD8, 0xFF]) {
        Some("image/jpeg")
    } else if bytes.starts_with(&[0x89, b'P', b'N', b'G', 0x0D, 0x0A, 0x1A, 0x0A]) {
        Some("image/png")
    } else if bytes.len() >= 12 && &bytes[0..4] == b"RIFF" && &bytes[8..12] == b"WEBP" {
        Some("image/webp")
    } else if bytes.starts_with(b"BM") {
        Some("image/bmp")
    } else {
        None
    }
}

fn encode_base64(input: &[u8]) -> String {
    const TABLE: &[u8; 64] = b"ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
    let mut out = String::with_capacity(((input.len() + 2) / 3) * 4);
    for chunk in input.chunks(3) {
        let b0 = chunk[0] as u32;
        let b1 = if chunk.len() > 1 { chunk[1] as u32 } else { 0 };
        let b2 = if chunk.len() > 2 { chunk[2] as u32 } else { 0 };
        let n = (b0 << 16) | (b1 << 8) | b2;
        out.push(TABLE[((n >> 18) & 0x3F) as usize] as char);
        out.push(TABLE[((n >> 12) & 0x3F) as usize] as char);
        out.push(if chunk.len() > 1 {
            TABLE[((n >> 6) & 0x3F) as usize] as char
        } else {
            '='
        });
        out.push(if chunk.len() > 2 {
            TABLE[(n & 0x3F) as usize] as char
        } else {
            '='
        });
    }
    out
}

#[cfg(target_os = "windows")]
fn read_windows_wallpaper_data_url() -> Option<String> {
    #[link(name = "user32")]
    unsafe extern "system" {
        fn SystemParametersInfoW(
            ui_action: u32,
            ui_param: u32,
            pv_param: *mut u16,
            f_win_ini: u32,
        ) -> i32;
    }

    const SPI_GETDESKWALLPAPER: u32 = 0x0073;
    let mut candidates: Vec<(PathBuf, usize)> = Vec::new();
    if let Some(appdata) = std::env::var_os("APPDATA") {
        candidates.push((
            PathBuf::from(appdata).join("Microsoft/Windows/Themes/TranscodedWallpaper"),
            4_194_304,
        ));
    }
    let mut wide = [0u16; 260];
    let ok = unsafe { SystemParametersInfoW(SPI_GETDESKWALLPAPER, 260, wide.as_mut_ptr(), 0) };
    if ok != 0 {
        let len = wide.iter().position(|&c| c == 0).unwrap_or(wide.len());
        if len > 0 {
            candidates.push((
                PathBuf::from(String::from_utf16_lossy(&wide[..len])),
                8_388_608,
            ));
        }
    }

    for (path, max_bytes) in candidates {
        let Ok(meta) = std::fs::metadata(&path) else {
            continue;
        };
        let sz = meta.len() as usize;
        if !(1_024..=max_bytes).contains(&sz) {
            continue;
        }
        let Ok(bytes) = std::fs::read(&path) else {
            continue;
        };
        if let Some(mime) = detect_image_mime(&bytes) {
            return Some(format!("data:{mime};base64,{}", encode_base64(&bytes)));
        }
    }
    None
}

#[cfg(not(target_os = "windows"))]
fn read_windows_wallpaper_data_url() -> Option<String> {
    None
}

#[tauri::command]
fn get_desktop_wallpaper_data_url() -> Option<String> {
    read_windows_wallpaper_data_url()
}

#[tauri::command]
async fn export_diagnostics_json(backend: State<'_, Arc<AppBackend>>) -> Result<String, String> {
    let ping = backend
        .coord
        .execute(HardwareCommand::Ping {
            operation_id: "diag-ping".into(),
        })
        .await;
    let presets = backend
        .coord
        .execute(HardwareCommand::GetPresetCatalog {
            operation_id: "diag-presets".into(),
        })
        .await
        .preset_catalog
        .unwrap_or_else(PresetCatalogState::built_in_defaults);
    let auto_res = backend
        .coord
        .execute(HardwareCommand::GetAutomationConfig {
            operation_id: "diag-auto".into(),
        })
        .await;
    let telemetry = merged_telemetry(&backend);
    let (active_mode, turbo_tier, strong_cooling) = {
        let rt = backend.runtime_state.lock().unwrap();
        (rt.active_mode, rt.turbo_tier, rt.strong_cooling)
    };
    let (connected, last_error, bios_version, mux_mode) = {
        let lc = backend.live_cache.lock().unwrap();
        (
            lc.connected,
            lc.last_error.clone(),
            lc.bios_version.clone(),
            lc.current_mux,
        )
    };
    let settings = backend.app_settings.lock().unwrap().clone();
    let payload = serde_json::json!({
        "app": "XISURA 蛟龙控制台",
        "version": env!("CARGO_PKG_VERSION"),
        "backendMode": backend_mode_label(connected),
        "serviceConnected": connected,
        "serviceError": last_error,
        "biosVersion": bios_version,
        "currentMuxMode": mux_mode,
        "windowsPowerMode": get_windows_power_mode(),
        "supportedRefreshRates": list_supported_refresh_rates(),
        "appSettings": settings,
        "activeMode": active_mode,
        "turboTier": turbo_tier,
        "strongCoolingActive": strong_cooling,
        "recoveryNote": ping.recovery_note,
        "presetCatalogRevision": presets.revision,
        "presetCount": presets.presets.len(),
        "automationStatus": auto_res.automation_status,
        "telemetry": telemetry,
    });
    serde_json::to_string_pretty(&payload).map_err(|e| e.to_string())
}

fn persist_window_size(app: &AppHandle, win: &tauri::WebviewWindow) {
    let Some(backend) = app.try_state::<Arc<AppBackend>>() else {
        return;
    };
    let mut s = backend.app_settings.lock().unwrap();
    if !s.remember_size {
        return;
    }
    if win.is_maximized().unwrap_or(false) || win.is_minimized().unwrap_or(false) {
        return;
    }
    if let (Ok(sz), Ok(scale)) = (win.inner_size(), win.scale_factor()) {
        let lw = (sz.width as f64 / scale).round() as u32;
        let lh = (sz.height as f64 / scale).round() as u32;
        if (960..=3840).contains(&lw) && (600..=2400).contains(&lh) {
            s.window_width = Some(lw);
            s.window_height = Some(lh);
            let _ = save_app_settings(&app_data_dir(), &s);
        }
    }
}

fn graceful_exit(app: &AppHandle) {
    if let Some(backend) = app.try_state::<Arc<AppBackend>>() {
        let keep = backend.app_settings.lock().unwrap().keep_on_exit;
        let ipc = Arc::clone(&backend.service_ipc);
        let _ = std::thread::spawn(move || ipc.end_session(keep)).join();
    }
    app.exit(0);
}

#[tauri::command]
fn window_close_to_tray(app: AppHandle, backend: State<'_, Arc<AppBackend>>) {
    if let Some(win) = app.get_webview_window("main") {
        persist_window_size(&app, &win);
    }
    let mode = backend.app_settings.lock().unwrap().close_behavior.clone();
    match mode.as_str() {
        "exit" => graceful_exit(&app),
        "hide" => {
            if let Some(win) = app.get_webview_window("main") {
                let _ = win.hide();
            }
        }
        _ => {
            if let Some(win) = app.get_webview_window("main") {
                let _ = win.destroy();
            }
        }
    }
}

fn show_or_recreate_main(app: &AppHandle) {
    if let Some(win) = app.get_webview_window("main") {
        let _ = win.unminimize();
        let _ = win.show();
        let _ = win.set_focus();
        if let Some(b) = app.try_state::<Arc<AppBackend>>() {
            let mode = b.runtime_state.lock().unwrap().active_mode;
            apply_mode_icon(app, mode);
        }
        return;
    }
    let (w, h) = app
        .try_state::<Arc<AppBackend>>()
        .map(|b| {
            let s = b.app_settings.lock().unwrap();
            if s.remember_size {
                (
                    s.window_width.unwrap_or(1360) as f64,
                    s.window_height.unwrap_or(850) as f64,
                )
            } else {
                (1360.0, 850.0)
            }
        })
        .unwrap_or((1360.0, 850.0));

    if let Ok(win) = WebviewWindowBuilder::new(app, "main", WebviewUrl::App("index.html".into()))
        .title("XISURA 蛟龙控制台")
        .inner_size(w, h)
        .min_inner_size(1120.0, 700.0)
        .decorations(false)
        .center()
        .build()
    {
        if let Some(b) = app.try_state::<Arc<AppBackend>>() {
            let mode = b.runtime_state.lock().unwrap().active_mode;
            if let Ok(img) = Image::from_bytes(mode_icon_bytes(mode)) {
                let _ = win.set_icon(img);
            }
        }
    }
}

#[cfg(target_os = "windows")]
fn apply_win11_rounded_corners(win: &tauri::WebviewWindow) {
    #[link(name = "dwmapi")]
    unsafe extern "system" {
        fn DwmSetWindowAttribute(
            hwnd: *mut std::ffi::c_void,
            dw_attribute: u32,
            pv_attribute: *const std::ffi::c_void,
            cb_attribute: u32,
        ) -> i32;
    }

    const DWMWA_WINDOW_CORNER_PREFERENCE: u32 = 33;
    const DWMWCP_ROUND: u32 = 2;
    if let Ok(hwnd) = win.hwnd() {
        let pref = DWMWCP_ROUND;
        unsafe {
            let _ = DwmSetWindowAttribute(
                hwnd.0 as *mut std::ffi::c_void,
                DWMWA_WINDOW_CORNER_PREFERENCE,
                &pref as *const u32 as *const std::ffi::c_void,
                std::mem::size_of::<u32>() as u32,
            );
        }
    }
}

#[cfg(not(target_os = "windows"))]
fn apply_win11_rounded_corners(_win: &tauri::WebviewWindow) {}

fn position_quick_console(win: &tauri::WebviewWindow) {
    const LOGICAL_W: f64 = 368.0;
    const LOGICAL_H: f64 = 496.0;
    const MARGIN: f64 = 12.0;
    if let Ok(Some(mon)) = win.primary_monitor() {
        let scale = mon.scale_factor();
        let wa = mon.work_area();
        let pw = (LOGICAL_W * scale).round() as i32;
        let ph = (LOGICAL_H * scale).round() as i32;
        let pm = (MARGIN * scale).round() as i32;
        let x = wa.position.x + wa.size.width as i32 - pw - pm;
        let y = wa.position.y + wa.size.height as i32 - ph - pm;
        let _ = win.set_position(PhysicalPosition::new(x, y));
    }
}

fn toggle_quick_console(app: &AppHandle) {
    if let Some(qc) = app.get_webview_window("quick-console") {
        if qc.is_visible().unwrap_or(false) {
            let _ = qc.hide();
        } else {
            position_quick_console(&qc);
            let _ = qc.show();
            let _ = qc.set_focus();
        }
        return;
    }
    if let Ok(qc) = WebviewWindowBuilder::new(
        app,
        "quick-console",
        WebviewUrl::App("index.html?surface=tray-console".into()),
    )
    .title("XISURA 快捷控制台")
    .inner_size(368.0, 496.0)
    .decorations(false)
    .resizable(false)
    .always_on_top(true)
    .skip_taskbar(true)
    .focused(true)
    .build()
    {
        position_quick_console(&qc);
        apply_win11_rounded_corners(&qc);
        let qc_clone = qc.clone();
        qc.on_window_event(move |ev| {
            if let WindowEvent::Focused(false) = ev {
                let _ = qc_clone.hide();
            }
        });
    }
}

#[tauri::command]
fn open_main_page(app: AppHandle, page: String) {
    if let Some(qc) = app.get_webview_window("quick-console") {
        let _ = qc.hide();
    }
    show_or_recreate_main(&app);
    let _ = app.emit("xisura-navigate", page);
}

#[tauri::command]
fn hide_quick_console(app: AppHandle) {
    if let Some(qc) = app.get_webview_window("quick-console") {
        let _ = qc.hide();
    }
}

fn spawn_service_poller(app: AppHandle, backend: Arc<AppBackend>) {
    tauri::async_runtime::spawn(async move {
        let mut tick = 0u32;
        let mut backoff_ticks = 0u32;
        loop {
            tokio::time::sleep(Duration::from_millis(1200)).await;
            if backoff_ticks > 0 {
                backoff_ticks -= 1;
                continue;
            }
            tick = tick.wrapping_add(1);
            // Every ~4.8s, pull full device state so physical hotkey mode switches sync back automatically!
            if tick % 4 == 0 {
                let ipc = Arc::clone(&backend.service_ipc);
                match tokio::task::spawn_blocking(move || ipc.get_device_state()).await {
                    Ok(Ok(ds)) => {
                        if let Some(new_mode) = sync_device_state_into_cache(&backend, ds) {
                            apply_mode_icon(&app, new_mode);
                            notify_state_changed(&app);
                        }
                    }
                    Ok(Err(err)) => {
                        let mut lc = backend.live_cache.lock().unwrap();
                        lc.connected = false;
                        lc.last_error = Some(err);
                        backoff_ticks = 2;
                    }
                    Err(_) => {
                        backoff_ticks = 2;
                    }
                }
                continue;
            }

            let ipc = Arc::clone(&backend.service_ipc);
            let snap_res = tokio::task::spawn_blocking(move || ipc.get_snapshot()).await;
            match snap_res {
                Ok(Ok(snap)) => {
                    let ac_now = snap.ac_power_connected;
                    let prev_ac = {
                        let mut lc = backend.live_cache.lock().unwrap();
                        lc.connected = true;
                        lc.last_error = None;
                        let prev = lc.last_ac_state;
                        if ac_now.is_some() {
                            lc.last_ac_state = ac_now;
                        }
                        lc.last_snapshot = Some(snap);
                        prev
                    };
                    if let (Some(prev), Some(curr)) = (prev_ac, ac_now) {
                        if prev != curr {
                            let auto_hz = backend.app_settings.lock().unwrap().auto_refresh_on_power;
                            if auto_hz {
                                let rates = list_supported_refresh_rates();
                                let target = if curr {
                                    rates.iter().copied().max().unwrap_or(240)
                                } else {
                                    rates
                                        .iter()
                                        .copied()
                                        .min_by_key(|r| (*r as i32 - 60).abs())
                                        .unwrap_or(60)
                                };
                                let _ = win_set_refresh_rate(target);
                            }
                        }
                    }
                }
                Ok(Err(err)) => {
                    let mut lc = backend.live_cache.lock().unwrap();
                    lc.connected = false;
                    lc.last_error = Some(err);
                    backoff_ticks = 2;
                }
                Err(_) => {
                    backoff_ticks = 2;
                }
            }
        }
    });
}

fn spawn_tray_mode_change(app: &AppHandle, mode: ControlModeId) {
    let app_c = app.clone();
    tauri::async_runtime::spawn(async move {
        if let Some(b) = app_c.try_state::<Arc<AppBackend>>() {
            let hw = mode.default_hardware_mode();
            if is_service_connected(&b) {
                if run_ipc_cmd(b.inner(), move |ipc| ipc.set_performance_mode(hw))
                    .await
                    .is_err()
                {
                    notify_state_changed(&app_c);
                    return;
                }
            }
            b.runtime_state.lock().unwrap().active_mode = mode;
        }
        apply_mode_icon(&app_c, mode);
        notify_state_changed(&app_c);
    });
}

fn spawn_tray_strong_cooling_toggle(app: &AppHandle) {
    let app_c = app.clone();
    tauri::async_runtime::spawn(async move {
        if let Some(b) = app_c.try_state::<Arc<AppBackend>>() {
            let target = !b.runtime_state.lock().unwrap().strong_cooling;
            if is_service_connected(&b) {
                if run_ipc_cmd(b.inner(), move |ipc| ipc.set_strong_cooling(target))
                    .await
                    .is_err()
                {
                    notify_state_changed(&app_c);
                    return;
                }
            }
            let mut rt = b.runtime_state.lock().unwrap();
            rt.strong_cooling = target;
            rt.active_fan_plan.mode = if target {
                FanControlMode::StrongCooling
            } else {
                FanControlMode::Auto
            };
        }
        notify_state_changed(&app_c);
    });
}

pub fn run() {
    let data_dir = app_data_dir();
    let loaded_settings = load_app_settings(&data_dir);
    let provider = Arc::new(MockHardwareProvider::default());
    let coord = Arc::new(ServiceCoordinator::open(provider, data_dir));
    let live_ro = Arc::new(WindowsReadOnlyTelemetryReader::new(true));
    let service_ipc = Arc::new(ServiceIpcClient::default());
    let backend = Arc::new(AppBackend {
        coord,
        live_ro,
        service_ipc,
        runtime_state: Mutex::new(UiRuntimeState {
            active_mode: ControlModeId::Office,
            active_preset_slot: ControlModeId::Office.default_slot(),
            turbo_tier: TurboBranchTier::Standard,
            strong_cooling: false,
            active_fan_plan: FanPlan {
                mode: FanControlMode::Auto,
                fixed_duty_percent: 60,
                max_rpm: None,
                fixed_rpm: Some(3000),
                cpu_curve: FanPlan::recommended_curve(0),
                gpu_curve: FanPlan::recommended_curve(0),
            },
            recovery_note: None,
        }),
        app_settings: Mutex::new(loaded_settings.clone()),
        live_cache: Mutex::new(ServiceLiveCache {
            connected: false,
            last_error: None,
            board_product: None,
            bios_version: None,
            cpu_model: None,
            gpu_name: None,
            current_mux: MuxMode::Hybrid,
            cpu_readback: None,
            gpu_readback: None,
            last_snapshot: None,
            battery_health: None,
            last_ac_state: None,
        }),
    });

    // Eager initial connection to JiaolongControlService so frame 1 shows real hardware state!
    if let Ok(ds) = backend.service_ipc.get_device_state() {
        let _ = sync_device_state_into_cache(&backend, ds);
    }

    let poller_backend = Arc::clone(&backend);
    let initial_mode = backend.runtime_state.lock().unwrap().active_mode;

    tauri::Builder::default()
        .manage(backend)
        .setup(move |app| {
            // Restore remembered main window size on cold start
            if loaded_settings.remember_size {
                if let (Some(w), Some(h)) = (loaded_settings.window_width, loaded_settings.window_height) {
                    if let Some(win) = app.get_webview_window("main") {
                        let _ = win.set_size(tauri::LogicalSize::new(w as f64, h as f64));
                    }
                }
            }

            spawn_service_poller(app.handle().clone(), poller_backend);

            let open_item = MenuItem::with_id(app, "open", "打开控制台", true, None::<&str>)?;
            let sep1 = PredefinedMenuItem::separator(app)?;
            let mode_office = MenuItem::with_id(app, "mode_office", "切换 · 办公", true, None::<&str>)?;
            let mode_game = MenuItem::with_id(app, "mode_gaming", "切换 · 游戏", true, None::<&str>)?;
            let mode_turbo = MenuItem::with_id(app, "mode_turbo", "切换 · 狂飙", true, None::<&str>)?;
            let toggle_cool = MenuItem::with_id(app, "toggle_cool", "强冷散热开关", true, None::<&str>)?;
            let sep2 = PredefinedMenuItem::separator(app)?;
            let quit_item = MenuItem::with_id(app, "quit", "退出 XISURA", true, None::<&str>)?;
            let menu = Menu::with_items(
                app,
                &[
                    &open_item,
                    &sep1,
                    &mode_office,
                    &mode_game,
                    &mode_turbo,
                    &toggle_cool,
                    &sep2,
                    &quit_item,
                ],
            )?;

            let mut tray = TrayIconBuilder::with_id("xisura-tray")
                .menu(&menu)
                .tooltip("XISURA 蛟龙控制台")
                .on_menu_event(|app, event| match event.id().as_ref() {
                    "open" => show_or_recreate_main(app),
                    "mode_office" => spawn_tray_mode_change(app, ControlModeId::Office),
                    "mode_gaming" => spawn_tray_mode_change(app, ControlModeId::Gaming),
                    "mode_turbo" => spawn_tray_mode_change(app, ControlModeId::Turbo),
                    "toggle_cool" => spawn_tray_strong_cooling_toggle(app),
                    "quit" => graceful_exit(app),
                    _ => {}
                })
                .on_tray_icon_event(|tray, event| {
                    if let TrayIconEvent::Click {
                        button: MouseButton::Left,
                        button_state: MouseButtonState::Up,
                        ..
                    } = event
                    {
                        toggle_quick_console(tray.app_handle());
                    }
                });

            if let Ok(img) = Image::from_bytes(ICON_OFFICE) {
                tray = tray.icon(img);
            } else if let Some(icon) = app.default_window_icon() {
                tray = tray.icon(icon.clone());
            }
            let _ = tray.build(app)?;
            apply_mode_icon(app.handle(), initial_mode);
            Ok(())
        })
        .on_window_event(|window, event| {
            if window.label() == "quick-console" {
                return;
            }
            if let WindowEvent::CloseRequested { api, .. } = event {
                if let Some(win) = window.app_handle().get_webview_window("main") {
                    persist_window_size(window.app_handle(), &win);
                }
                let mode = window
                    .app_handle()
                    .try_state::<Arc<AppBackend>>()
                    .map(|b| b.app_settings.lock().unwrap().close_behavior.clone())
                    .unwrap_or_else(|| "destroy".to_owned());
                match mode.as_str() {
                    "exit" => graceful_exit(window.app_handle()),
                    "hide" => {
                        api.prevent_close();
                        let _ = window.hide();
                    }
                    _ => {
                        api.prevent_close();
                        let _ = window.destroy();
                    }
                }
            }
        })
        .invoke_handler(tauri::generate_handler![
            get_bootstrap,
            reconnect_service,
            get_telemetry,
            set_mode,
            apply_preset_slot,
            apply_turbo_branch,
            set_strong_cooling,
            apply_fan_plan,
            apply_cpu_tuning,
            submit_cpu_smu_limit,
            apply_advanced_cpu_limits,
            apply_gpu_tuning,
            set_gpu_frequency_limit,
            set_gpu_voltage_boost,
            set_gpu_voltage_lock,
            reset_gpu_vf_curve,
            set_mux_mode,
            apply_lighting,
            set_quick_setting,
            save_preset,
            update_automation,
            release_manual_override,
            get_app_settings,
            update_app_settings,
            set_display_refresh_rate,
            set_windows_power_mode,
            turn_off_display,
            set_close_behavior,
            get_desktop_wallpaper_data_url,
            open_main_page,
            hide_quick_console,
            export_diagnostics_json,
            window_minimize,
            window_toggle_maximize,
            window_close_to_tray,
        ])
        .run(tauri::generate_context!())
        .expect("error while running XISURA Tauri v2 application");
}

#[cfg(test)]
mod wallpaper_tests {
    use super::*;

    #[test]
    fn encodes_base64_rfc4648() {
        assert_eq!(encode_base64(b""), "");
        assert_eq!(encode_base64(b"f"), "Zg==");
        assert_eq!(encode_base64(b"fo"), "Zm8=");
        assert_eq!(encode_base64(b"foo"), "Zm9v");
        assert_eq!(encode_base64(b"foobar"), "Zm9vYmFy");
    }

    #[test]
    fn detects_image_mimes() {
        assert_eq!(
            detect_image_mime(&[0xFF, 0xD8, 0xFF, 0xE0]),
            Some("image/jpeg")
        );
        assert_eq!(
            detect_image_mime(&[0x89, b'P', b'N', b'G', 0x0D, 0x0A, 0x1A, 0x0A, 0]),
            Some("image/png")
        );
        assert_eq!(
            detect_image_mime(b"RIFF\x00\x00\x00\x00WEBP"),
            Some("image/webp")
        );
        assert_eq!(detect_image_mime(b"BM\x00\x00"), Some("image/bmp"));
        assert_eq!(detect_image_mime(b"GIF89a"), None);
    }

    #[cfg(target_os = "windows")]
    #[test]
    fn reads_windows_wallpaper_without_panicking() {
        if let Some(url) = read_windows_wallpaper_data_url() {
            assert!(url.starts_with("data:image/"));
            assert!(url.contains(";base64,"));
        }
    }
}
