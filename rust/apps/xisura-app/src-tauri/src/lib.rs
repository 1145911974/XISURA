use jiaolong_contracts::{
    AutomationConfig, AutomationStatus, BackgroundAssetDescriptor, ControlModeId, CpuTuningPlan,
    FanControlMode, FanPlan, GpuTuningPlan, HardwareCommand, KeyboardLightingPlan, ModePreset,
    PresetCatalogState, QuickSettingKey, QuickSettingsState, StaticBackgroundCatalog,
    TelemetrySnapshot, TurboBranchTier,
};
use jiaolong_hardware::{MockHardwareProvider, WindowsReadOnlyTelemetryReader};
use jiaolong_service::ServiceCoordinator;
use serde::Serialize;
use std::path::PathBuf;
use std::sync::{Arc, Mutex};
use tauri::{
    image::Image,
    menu::{Menu, MenuItem, PredefinedMenuItem},
    tray::{MouseButton, MouseButtonState, TrayIconBuilder, TrayIconEvent},
    AppHandle, Emitter, Manager, PhysicalPosition, State, WebviewUrl, WebviewWindowBuilder,
    WindowEvent,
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

struct AppBackend {
    coord: Arc<ServiceCoordinator<MockHardwareProvider>>,
    live_ro: Arc<WindowsReadOnlyTelemetryReader>,
    runtime_state: Mutex<UiRuntimeState>,
}

struct UiRuntimeState {
    active_mode: ControlModeId,
    active_preset_slot: u8,
    turbo_tier: TurboBranchTier,
    strong_cooling: bool,
    active_fan_plan: FanPlan,
    close_behavior: String,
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
}

fn app_data_dir() -> PathBuf {
    std::env::var_os("LOCALAPPDATA")
        .map(PathBuf::from)
        .unwrap_or_else(std::env::temp_dir)
        .join("XisuraRustDev")
}

fn merged_telemetry(backend: &AppBackend) -> TelemetrySnapshot {
    let mut snap = backend
        .live_ro
        .read_snapshot()
        .unwrap_or_default();
    let rt = backend.runtime_state.lock().unwrap();
    snap.active_mode = Some(rt.active_mode);
    snap.strong_cooling_active = Some(rt.strong_cooling);
    if rt.strong_cooling {
        snap.cpu_fan_rpm = Some(5200);
        snap.gpu_fan_rpm = Some(5280);
    } else if rt.active_fan_plan.mode == FanControlMode::Fixed && snap.cpu_fan_rpm.is_none() {
        if let Some(rpm) = rt.active_fan_plan.fixed_rpm {
            snap.cpu_fan_rpm = Some(rpm.into());
            if snap.gpu_fan_rpm.is_none() {
                snap.gpu_fan_rpm = Some(rpm.into());
            }
        }
    }
    snap
}

#[tauri::command]
async fn get_bootstrap(backend: State<'_, Arc<AppBackend>>) -> Result<BootstrapPayload, String> {
    let ping = backend
        .coord
        .execute(HardwareCommand::Ping {
            operation_id: "boot-ping".into(),
        })
        .await;
    let qs = backend
        .coord
        .execute(HardwareCommand::GetQuickSettings {
            operation_id: "boot-qs".into(),
        })
        .await
        .quick_settings
        .unwrap_or_else(QuickSettingsState::default_state);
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
    Ok(BootstrapPayload {
        active_mode,
        active_preset_slot,
        turbo_tier,
        strong_cooling_active,
        active_fan_plan,
        telemetry: merged_telemetry(&backend),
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
        backend_mode: "Tauri v2 · 隔离只读遥测".to_owned(),
    })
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
async fn apply_gpu_tuning(
    backend: State<'_, Arc<AppBackend>>,
    plan: GpuTuningPlan,
) -> Result<(), String> {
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
    Ok(())
}

#[tauri::command]
async fn apply_lighting(
    backend: State<'_, Arc<AppBackend>>,
    plan: KeyboardLightingPlan,
) -> Result<(), String> {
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
    backend.runtime_state.lock().unwrap().close_behavior = normalized.to_owned();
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
            candidates.push((PathBuf::from(String::from_utf16_lossy(&wide[..len])), 8_388_608));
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
    let (active_mode, turbo_tier, strong_cooling, close_behavior) = {
        let rt = backend.runtime_state.lock().unwrap();
        (
            rt.active_mode,
            rt.turbo_tier,
            rt.strong_cooling,
            rt.close_behavior.clone(),
        )
    };
    let payload = serde_json::json!({
        "app": "XISURA 蛟龙控制台",
        "version": env!("CARGO_PKG_VERSION"),
        "backendMode": "Tauri v2 · 隔离只读遥测",
        "activeMode": active_mode,
        "turboTier": turbo_tier,
        "strongCoolingActive": strong_cooling,
        "closeBehavior": close_behavior,
        "recoveryNote": ping.recovery_note,
        "presetCatalogRevision": presets.revision,
        "presetCount": presets.presets.len(),
        "automationStatus": auto_res.automation_status,
        "telemetry": telemetry,
    });
    serde_json::to_string_pretty(&payload).map_err(|e| e.to_string())
}

/// Applies configured close behavior (`destroy` to release WebView2 RAM, `hide`, or `exit`).
#[tauri::command]
fn window_close_to_tray(app: AppHandle, backend: State<'_, Arc<AppBackend>>) {
    let mode = backend.runtime_state.lock().unwrap().close_behavior.clone();
    match mode.as_str() {
        "exit" => app.exit(0),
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
    if let Ok(win) = WebviewWindowBuilder::new(app, "main", WebviewUrl::App("index.html".into()))
        .title("XISURA 蛟龙控制台")
        .inner_size(1360.0, 850.0)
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
    const LOGICAL_W: f64 = 400.0;
    const LOGICAL_H: f64 = 632.0;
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
    .inner_size(400.0, 632.0)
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

pub fn run() {
    let provider = Arc::new(MockHardwareProvider::default());
    let coord = Arc::new(ServiceCoordinator::open(provider, app_data_dir()));
    let live_ro = Arc::new(WindowsReadOnlyTelemetryReader::new(true));
    let backend = Arc::new(AppBackend {
        coord,
        live_ro,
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
            close_behavior: "destroy".to_owned(),
            recovery_note: None,
        }),
    });

    tauri::Builder::default()
        .manage(backend)
        .setup(|app| {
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
                    "mode_office" => {
                        if let Some(b) = app.try_state::<Arc<AppBackend>>() {
                            b.runtime_state.lock().unwrap().active_mode = ControlModeId::Office;
                        }
                        apply_mode_icon(app, ControlModeId::Office);
                        notify_state_changed(app);
                    }
                    "mode_gaming" => {
                        if let Some(b) = app.try_state::<Arc<AppBackend>>() {
                            b.runtime_state.lock().unwrap().active_mode = ControlModeId::Gaming;
                        }
                        apply_mode_icon(app, ControlModeId::Gaming);
                        notify_state_changed(app);
                    }
                    "mode_turbo" => {
                        if let Some(b) = app.try_state::<Arc<AppBackend>>() {
                            b.runtime_state.lock().unwrap().active_mode = ControlModeId::Turbo;
                        }
                        apply_mode_icon(app, ControlModeId::Turbo);
                        notify_state_changed(app);
                    }
                    "toggle_cool" => {
                        if let Some(b) = app.try_state::<Arc<AppBackend>>() {
                            let mut rt = b.runtime_state.lock().unwrap();
                            rt.strong_cooling = !rt.strong_cooling;
                        }
                        notify_state_changed(app);
                    }
                    "quit" => app.exit(0),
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
            apply_mode_icon(app.handle(), ControlModeId::Office);
            Ok(())
        })
        .on_window_event(|window, event| {
            if window.label() == "quick-console" {
                return;
            }
            // Honor configured close behavior (default: destroy WebView2 to release RAM while keeping tray).
            if let WindowEvent::CloseRequested { api, .. } = event {
                let mode = window
                    .app_handle()
                    .try_state::<Arc<AppBackend>>()
                    .map(|b| b.runtime_state.lock().unwrap().close_behavior.clone())
                    .unwrap_or_else(|| "destroy".to_owned());
                match mode.as_str() {
                    "exit" => {}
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
            get_telemetry,
            set_mode,
            apply_preset_slot,
            apply_turbo_branch,
            set_strong_cooling,
            apply_fan_plan,
            apply_cpu_tuning,
            apply_gpu_tuning,
            apply_lighting,
            set_quick_setting,
            save_preset,
            update_automation,
            release_manual_override,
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
        assert_eq!(detect_image_mime(&[0xFF, 0xD8, 0xFF, 0xE0]), Some("image/jpeg"));
        assert_eq!(
            detect_image_mime(&[0x89, b'P', b'N', b'G', 0x0D, 0x0A, 0x1A, 0x0A, 0]),
            Some("image/png")
        );
        assert_eq!(detect_image_mime(b"RIFF\x00\x00\x00\x00WEBP"), Some("image/webp"));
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
