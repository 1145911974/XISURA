use serde::{Deserialize, Serialize};
use std::path::PathBuf;

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct AppSettings {
    #[serde(default)]
    pub startup: bool,
    #[serde(default = "default_true")]
    pub remember_size: bool,
    #[serde(default = "default_true")]
    pub keep_on_exit: bool,
    #[serde(default = "default_tray_theme")]
    pub tray_theme: String,
    #[serde(default = "default_true")]
    pub auto_refresh_on_power: bool,
    #[serde(default = "default_close_behavior")]
    pub close_behavior: String,
    #[serde(default)]
    pub window_width: Option<u32>,
    #[serde(default)]
    pub window_height: Option<u32>,
}

fn default_true() -> bool {
    true
}
fn default_tray_theme() -> String {
    "dark".to_owned()
}
fn default_close_behavior() -> String {
    "destroy".to_owned()
}

impl Default for AppSettings {
    fn default() -> Self {
        Self {
            startup: false,
            remember_size: true,
            keep_on_exit: true,
            tray_theme: default_tray_theme(),
            auto_refresh_on_power: true,
            close_behavior: default_close_behavior(),
            window_width: None,
            window_height: None,
        }
    }
}

pub fn settings_path(data_dir: &PathBuf) -> PathBuf {
    data_dir.join("app_settings.json")
}

pub fn load_app_settings(data_dir: &PathBuf) -> AppSettings {
    let path = settings_path(data_dir);
    let Ok(raw) = std::fs::read_to_string(&path) else {
        let mut s = AppSettings::default();
        s.startup = get_autostart();
        return s;
    };
    let mut parsed: AppSettings = serde_json::from_str(&raw).unwrap_or_default();
    if parsed.tray_theme != "light" {
        parsed.tray_theme = "dark".to_owned();
    }
    parsed.close_behavior = match parsed.close_behavior.as_str() {
        "hide" => "hide".to_owned(),
        "exit" => "exit".to_owned(),
        _ => "destroy".to_owned(),
    };
    parsed.startup = get_autostart();
    parsed
}

pub fn save_app_settings(data_dir: &PathBuf, settings: &AppSettings) -> Result<(), String> {
    std::fs::create_dir_all(data_dir).map_err(|e| format!("创建配置目录失败: {e}"))?;
    let target = settings_path(data_dir);
    let tmp = data_dir.join("app_settings.json.tmp");
    let json = serde_json::to_string_pretty(settings).map_err(|e| e.to_string())?;
    std::fs::write(&tmp, json).map_err(|e| format!("写入临时配置失败: {e}"))?;
    #[cfg(target_os = "windows")]
    if target.exists() {
        let _ = std::fs::remove_file(&target);
    }
    std::fs::rename(&tmp, &target).map_err(|e| format!("保存配置失败: {e}"))?;
    Ok(())
}

// ── Autostart (HKCU\Software\Microsoft\Windows\CurrentVersion\Run) ──

#[cfg(target_os = "windows")]
const RUN_SUBKEY: &str = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
#[cfg(target_os = "windows")]
const RUN_VALUE_NAME: &str = "XisuraControlCenter";

#[cfg(target_os = "windows")]
mod win32_reg {
    use std::ffi::c_void;

    pub const HKEY_CURRENT_USER: isize = -2147483647i32 as isize;
    pub const KEY_READ: u32 = 0x20019;
    pub const KEY_SET_VALUE: u32 = 0x0002;
    pub const REG_SZ: u32 = 1;
    pub const ERROR_SUCCESS: i32 = 0;

    #[link(name = "advapi32")]
    unsafe extern "system" {
        pub fn RegOpenKeyExW(
            h_key: isize,
            lp_sub_key: *const u16,
            ul_options: u32,
            sam_desired: u32,
            phk_result: *mut isize,
        ) -> i32;
        pub fn RegQueryValueExW(
            h_key: isize,
            lp_value_name: *const u16,
            lp_reserved: *mut u32,
            lp_type: *mut u32,
            lp_data: *mut u8,
            lpcb_data: *mut u32,
        ) -> i32;
        pub fn RegSetValueExW(
            h_key: isize,
            lp_value_name: *const u16,
            reserved: u32,
            dw_type: u32,
            lp_data: *const u8,
            cb_data: u32,
        ) -> i32;
        pub fn RegDeleteValueW(h_key: isize, lp_value_name: *const u16) -> i32;
        pub fn RegCloseKey(h_key: isize) -> i32;
    }

    pub fn _keep(_: *mut c_void) {}
}

#[cfg(target_os = "windows")]
pub fn get_autostart() -> bool {
    let sub: Vec<u16> = RUN_SUBKEY.encode_utf16().chain(Some(0)).collect();
    let name: Vec<u16> = RUN_VALUE_NAME.encode_utf16().chain(Some(0)).collect();
    let mut hkey: isize = 0;
    let rc = unsafe {
        win32_reg::RegOpenKeyExW(
            win32_reg::HKEY_CURRENT_USER,
            sub.as_ptr(),
            0,
            win32_reg::KEY_READ,
            &mut hkey,
        )
    };
    if rc != win32_reg::ERROR_SUCCESS {
        return false;
    }
    let mut len: u32 = 0;
    let mut kind: u32 = 0;
    let qrc = unsafe {
        win32_reg::RegQueryValueExW(
            hkey,
            name.as_ptr(),
            std::ptr::null_mut(),
            &mut kind,
            std::ptr::null_mut(),
            &mut len,
        )
    };
    unsafe {
        win32_reg::RegCloseKey(hkey);
    }
    qrc == win32_reg::ERROR_SUCCESS && kind == win32_reg::REG_SZ && len > 2
}

#[cfg(not(target_os = "windows"))]
pub fn get_autostart() -> bool {
    false
}

#[cfg(target_os = "windows")]
pub fn set_autostart(enabled: bool) -> Result<(), String> {
    let sub: Vec<u16> = RUN_SUBKEY.encode_utf16().chain(Some(0)).collect();
    let name: Vec<u16> = RUN_VALUE_NAME.encode_utf16().chain(Some(0)).collect();
    let mut hkey: isize = 0;
    let rc = unsafe {
        win32_reg::RegOpenKeyExW(
            win32_reg::HKEY_CURRENT_USER,
            sub.as_ptr(),
            0,
            win32_reg::KEY_SET_VALUE,
            &mut hkey,
        )
    };
    if rc != win32_reg::ERROR_SUCCESS {
        return Err(format!("打开自启动注册表项失败 (code={rc})"));
    }
    let res = if enabled {
        let exe = std::env::current_exe().map_err(|e| format!("获取程序路径失败: {e}"))?;
        let val = format!("\"{}\"", exe.display());
        let wide: Vec<u16> = val.encode_utf16().chain(Some(0)).collect();
        let bytes = unsafe {
            std::slice::from_raw_parts(wide.as_ptr() as *const u8, wide.len() * 2)
        };
        let s = unsafe {
            win32_reg::RegSetValueExW(
                hkey,
                name.as_ptr(),
                0,
                win32_reg::REG_SZ,
                bytes.as_ptr(),
                bytes.len() as u32,
            )
        };
        if s == win32_reg::ERROR_SUCCESS {
            Ok(())
        } else {
            Err(format!("写入自启动项失败 (code={s})"))
        }
    } else {
        let d = unsafe { win32_reg::RegDeleteValueW(hkey, name.as_ptr()) };
        // ERROR_FILE_NOT_FOUND (2) is fine when disabling
        if d == win32_reg::ERROR_SUCCESS || d == 2 {
            Ok(())
        } else {
            Err(format!("移除自启动项失败 (code={d})"))
        }
    };
    unsafe {
        win32_reg::RegCloseKey(hkey);
    }
    res
}

#[cfg(not(target_os = "windows"))]
pub fn set_autostart(_enabled: bool) -> Result<(), String> {
    Err("当前系统不支持开机自启设置".to_owned())
}

// ── Display Refresh Rate (EnumDisplaySettingsW / ChangeDisplaySettingsExW) ──

#[cfg(target_os = "windows")]
#[repr(C)]
struct DevModeW {
    dm_device_name: [u16; 32],
    dm_spec_version: u16,
    dm_driver_version: u16,
    dm_size: u16,
    dm_driver_extra: u16,
    dm_fields: u32,
    union1: [u8; 16],
    dm_color: i16,
    dm_duplex: i16,
    dm_y_resolution: i16,
    dm_tt_option: i16,
    dm_collate: i16,
    dm_form_name: [u16; 32],
    dm_log_pixels: u16,
    dm_bits_per_pel: u32,
    dm_pels_width: u32,
    dm_pels_height: u32,
    dm_display_flags: u32,
    dm_display_frequency: u32,
    dm_icm_method: u32,
    dm_icm_intent: u32,
    dm_media_type: u32,
    dm_dither_type: u32,
    dm_reserved1: u32,
    dm_reserved2: u32,
    dm_panning_width: u32,
    dm_panning_height: u32,
}

#[cfg(target_os = "windows")]
#[link(name = "user32")]
unsafe extern "system" {
    fn EnumDisplaySettingsW(
        lpsz_device_name: *const u16,
        i_mode_num: u32,
        lp_dev_mode: *mut DevModeW,
    ) -> i32;
    fn ChangeDisplaySettingsExW(
        lpsz_device_name: *const u16,
        lp_dev_mode: *mut DevModeW,
        hwnd: *mut std::ffi::c_void,
        dw_flags: u32,
        lparam: *mut std::ffi::c_void,
    ) -> i32;
    fn PostMessageW(
        h_wnd: isize,
        msg: u32,
        w_param: usize,
        l_param: isize,
    ) -> i32;
}

#[cfg(target_os = "windows")]
pub fn list_supported_refresh_rates() -> Vec<u32> {
    const ENUM_CURRENT_SETTINGS: u32 = u32::MAX;
    let mut cur: DevModeW = unsafe { std::mem::zeroed() };
    cur.dm_size = std::mem::size_of::<DevModeW>() as u16;
    if unsafe { EnumDisplaySettingsW(std::ptr::null(), ENUM_CURRENT_SETTINGS, &mut cur) } == 0 {
        return vec![60, 240];
    }
    let mut rates = Vec::new();
    let mut i: u32 = 0;
    loop {
        let mut dm: DevModeW = unsafe { std::mem::zeroed() };
        dm.dm_size = std::mem::size_of::<DevModeW>() as u16;
        if unsafe { EnumDisplaySettingsW(std::ptr::null(), i, &mut dm) } == 0 {
            break;
        }
        if dm.dm_pels_width == cur.dm_pels_width
            && dm.dm_pels_height == cur.dm_pels_height
            && dm.dm_bits_per_pel == cur.dm_bits_per_pel
            && (24..=1000).contains(&dm.dm_display_frequency)
            && !rates.contains(&dm.dm_display_frequency)
        {
            rates.push(dm.dm_display_frequency);
        }
        i += 1;
        if i > 2048 {
            break;
        }
    }
    rates.sort_unstable();
    if rates.is_empty() {
        rates.push(cur.dm_display_frequency);
    }
    rates
}

#[cfg(not(target_os = "windows"))]
pub fn list_supported_refresh_rates() -> Vec<u32> {
    vec![60, 165, 240]
}

#[cfg(target_os = "windows")]
pub fn set_display_refresh_rate(target_hz: u32) -> Result<u32, String> {
    const ENUM_CURRENT_SETTINGS: u32 = u32::MAX;
    const DM_DISPLAYFREQUENCY: u32 = 0x0040_0000;
    const CDS_UPDATEREGISTRY: u32 = 0x0000_0001;
    const DISP_CHANGE_SUCCESSFUL: i32 = 0;

    let mut cur: DevModeW = unsafe { std::mem::zeroed() };
    cur.dm_size = std::mem::size_of::<DevModeW>() as u16;
    if unsafe { EnumDisplaySettingsW(std::ptr::null(), ENUM_CURRENT_SETTINGS, &mut cur) } == 0 {
        return Err("无法读取当前显示模式".to_owned());
    }
    let supported = list_supported_refresh_rates();
    let chosen = supported
        .iter()
        .copied()
        .min_by_key(|r| (*r as i32 - target_hz as i32).abs())
        .unwrap_or(target_hz);
    if cur.dm_display_frequency == chosen {
        return Ok(chosen);
    }
    cur.dm_display_frequency = chosen;
    cur.dm_fields = DM_DISPLAYFREQUENCY;
    let rc = unsafe {
        ChangeDisplaySettingsExW(
            std::ptr::null(),
            &mut cur,
            std::ptr::null_mut(),
            CDS_UPDATEREGISTRY,
            std::ptr::null_mut(),
        )
    };
    if rc == DISP_CHANGE_SUCCESSFUL {
        Ok(chosen)
    } else {
        Err(format!("切换刷新率至 {chosen}Hz 失败 (code={rc})"))
    }
}

#[cfg(not(target_os = "windows"))]
pub fn set_display_refresh_rate(target_hz: u32) -> Result<u32, String> {
    Ok(target_hz)
}

// ── Windows Power Mode Overlay (powrprof.dll) ──

#[cfg(target_os = "windows")]
#[repr(C)]
#[derive(Clone, Copy, PartialEq, Eq)]
struct Guid {
    data1: u32,
    data2: u16,
    data3: u16,
    data4: [u8; 8],
}

#[cfg(target_os = "windows")]
const GUID_POWER_EFFICIENCY: Guid = Guid {
    data1: 0x961cc777,
    data2: 0x2547,
    data3: 0x4f9d,
    data4: [0x81, 0x74, 0x7d, 0x86, 0x18, 0x1b, 0x8a, 0x7a],
};
#[cfg(target_os = "windows")]
const GUID_POWER_BALANCED: Guid = Guid {
    data1: 0,
    data2: 0,
    data3: 0,
    data4: [0; 8],
};
#[cfg(target_os = "windows")]
const GUID_POWER_PERFORMANCE: Guid = Guid {
    data1: 0xded574b5,
    data2: 0x45a0,
    data3: 0x4f42,
    data4: [0x87, 0x37, 0x46, 0x34, 0x5c, 0x09, 0xc2, 0x38],
};

#[cfg(target_os = "windows")]
fn load_powrprof_fn(proc_name: &str) -> Option<*const std::ffi::c_void> {
    #[link(name = "kernel32")]
    unsafe extern "system" {
        fn LoadLibraryW(lp_lib_file_name: *const u16) -> *mut std::ffi::c_void;
        fn GetProcAddress(
            h_module: *mut std::ffi::c_void,
            lp_proc_name: *const u8,
        ) -> *const std::ffi::c_void;
    }
    let dll: Vec<u16> = "powrprof.dll".encode_utf16().chain(Some(0)).collect();
    let hmod = unsafe { LoadLibraryW(dll.as_ptr()) };
    if hmod.is_null() {
        return None;
    }
    let mut name = proc_name.as_bytes().to_vec();
    name.push(0);
    let ptr = unsafe { GetProcAddress(hmod, name.as_ptr()) };
    if ptr.is_null() {
        None
    } else {
        Some(ptr)
    }
}

#[cfg(target_os = "windows")]
pub fn get_windows_power_mode() -> String {
    type FnGetOverlay = unsafe extern "system" fn(*mut Guid) -> u32;
    let Some(ptr) = load_powrprof_fn("PowerGetEffectiveOverlayScheme") else {
        return "balanced".to_owned();
    };
    let func: FnGetOverlay = unsafe { std::mem::transmute(ptr) };
    let mut g = GUID_POWER_BALANCED;
    let rc = unsafe { func(&mut g) };
    if rc != 0 {
        return "balanced".to_owned();
    }
    if g == GUID_POWER_EFFICIENCY {
        "efficiency".to_owned()
    } else if g == GUID_POWER_PERFORMANCE {
        "performance".to_owned()
    } else {
        "balanced".to_owned()
    }
}

#[cfg(not(target_os = "windows"))]
pub fn get_windows_power_mode() -> String {
    "balanced".to_owned()
}

#[cfg(target_os = "windows")]
pub fn set_windows_power_mode(mode: &str) -> Result<String, String> {
    type FnSetOverlay = unsafe extern "system" fn(*const Guid) -> u32;
    let (norm, guid) = match mode {
        "efficiency" | "energy" | "betterBattery" => ("efficiency", GUID_POWER_EFFICIENCY),
        "performance" | "high" | "bestPerformance" => ("performance", GUID_POWER_PERFORMANCE),
        _ => ("balanced", GUID_POWER_BALANCED),
    };
    let Some(ptr) = load_powrprof_fn("PowerSetActiveOverlayScheme") else {
        return Err("当前系统不支持 Windows 电源模式覆盖策略".to_owned());
    };
    let func: FnSetOverlay = unsafe { std::mem::transmute(ptr) };
    let rc = unsafe { func(&guid) };
    if rc == 0 {
        Ok(norm.to_owned())
    } else {
        Err(format!("切换 Windows 电源模式失败 (code={rc})"))
    }
}

#[cfg(not(target_os = "windows"))]
pub fn set_windows_power_mode(mode: &str) -> Result<String, String> {
    Ok(mode.to_owned())
}

// ── Native Turn Off Display ──

#[cfg(target_os = "windows")]
pub fn turn_off_display_native() -> Result<(), String> {
    const HWND_BROADCAST: isize = 0xffff;
    const WM_SYSCOMMAND: u32 = 0x0112;
    const SC_MONITORPOWER: usize = 0xf170;
    let ok = unsafe { PostMessageW(HWND_BROADCAST, WM_SYSCOMMAND, SC_MONITORPOWER, 2) };
    if ok != 0 {
        Ok(())
    } else {
        Err("发送息屏指令失败".to_owned())
    }
}

#[cfg(not(target_os = "windows"))]
pub fn turn_off_display_native() -> Result<(), String> {
    Ok(())
}

// ── Pure Win32 Battery Health via SetupAPI + IOCTL_BATTERY_QUERY_INFORMATION ──

#[cfg(target_os = "windows")]
pub fn read_battery_health() -> Option<(f64, u64, u64)> {
    use std::ffi::c_void;

    const DIGCF_PRESENT: u32 = 0x0000_0002;
    const DIGCF_DEVICEINTERFACE: u32 = 0x0000_0010;
    const GENERIC_READ: u32 = 0x8000_0000;
    const GENERIC_WRITE: u32 = 0x4000_0000;
    const FILE_SHARE_READ: u32 = 0x0000_0001;
    const FILE_SHARE_WRITE: u32 = 0x0000_0002;
    const OPEN_EXISTING: u32 = 3;
    const INVALID_HANDLE_VALUE: *mut c_void = -1isize as *mut c_void;
    const IOCTL_BATTERY_QUERY_TAG: u32 = 0x0029_4040;
    const IOCTL_BATTERY_QUERY_INFORMATION: u32 = 0x0029_4044;
    const BATTERY_INFORMATION_LEVEL: u32 = 0;

    // GUID_DEVCLASS_BATTERY = {72631e54-78a4-11d0-bcf7-00aa00b7b32a}
    const GUID_DEVCLASS_BATTERY: Guid = Guid {
        data1: 0x7263_1e54,
        data2: 0x78a4,
        data3: 0x11d0,
        data4: [0xbc, 0xf7, 0x00, 0xaa, 0x00, 0xb7, 0xb3, 0x2a],
    };

    #[repr(C)]
    struct SpDeviceInterfaceData {
        cb_size: u32,
        interface_class_guid: Guid,
        flags: u32,
        reserved: usize,
    }

    #[repr(C)]
    struct BatteryQueryInformation {
        battery_tag: u32,
        information_level: u32,
        at_rate: i32,
    }

    #[repr(C)]
    struct BatteryInformation {
        capabilities: u32,
        technology: u8,
        reserved: [u8; 3],
        chemistry: [u8; 4],
        designed_capacity: u32,
        full_charged_capacity: u32,
        default_alert1: u32,
        default_alert2: u32,
        critical_bias: u32,
        cycle_count: u32,
    }

    #[link(name = "setupapi")]
    unsafe extern "system" {
        fn SetupDiGetClassDevsW(
            class_guid: *const Guid,
            enumerator: *const u16,
            hwnd_parent: *mut c_void,
            flags: u32,
        ) -> *mut c_void;
        fn SetupDiEnumDeviceInterfaces(
            device_info_set: *mut c_void,
            device_info_data: *mut c_void,
            interface_class_guid: *const Guid,
            member_index: u32,
            device_interface_data: *mut SpDeviceInterfaceData,
        ) -> i32;
        fn SetupDiGetDeviceInterfaceDetailW(
            device_info_set: *mut c_void,
            device_interface_data: *mut SpDeviceInterfaceData,
            device_interface_detail_data: *mut u8,
            device_interface_detail_data_size: u32,
            required_size: *mut u32,
            device_info_data: *mut c_void,
        ) -> i32;
        fn SetupDiDestroyDeviceInfoList(device_info_set: *mut c_void) -> i32;
    }

    #[link(name = "kernel32")]
    unsafe extern "system" {
        fn CreateFileW(
            lp_file_name: *const u16,
            dw_desired_access: u32,
            dw_share_mode: u32,
            lp_security_attributes: *mut c_void,
            dw_creation_disposition: u32,
            dw_flags_and_attributes: u32,
            h_template_file: *mut c_void,
        ) -> *mut c_void;
        fn DeviceIoControl(
            h_device: *mut c_void,
            dw_io_control_code: u32,
            lp_in_buffer: *const c_void,
            n_in_buffer_size: u32,
            lp_out_buffer: *mut c_void,
            n_out_buffer_size: u32,
            lp_bytes_returned: *mut u32,
            lp_overlapped: *mut c_void,
        ) -> i32;
        fn CloseHandle(h_object: *mut c_void) -> i32;
    }

    let hdev = unsafe {
        SetupDiGetClassDevsW(
            &GUID_DEVCLASS_BATTERY,
            std::ptr::null(),
            std::ptr::null_mut(),
            DIGCF_PRESENT | DIGCF_DEVICEINTERFACE,
        )
    };
    if hdev == INVALID_HANDLE_VALUE || hdev.is_null() {
        return None;
    }

    let mut total_design = 0u64;
    let mut total_full = 0u64;
    let mut idx = 0u32;

    while idx < 4 {
        let mut did = SpDeviceInterfaceData {
            cb_size: std::mem::size_of::<SpDeviceInterfaceData>() as u32,
            interface_class_guid: GUID_DEVCLASS_BATTERY,
            flags: 0,
            reserved: 0,
        };
        if unsafe {
            SetupDiEnumDeviceInterfaces(
                hdev,
                std::ptr::null_mut(),
                &GUID_DEVCLASS_BATTERY,
                idx,
                &mut did,
            )
        } == 0
        {
            break;
        }
        idx += 1;

        let mut req_size = 0u32;
        unsafe {
            SetupDiGetDeviceInterfaceDetailW(
                hdev,
                &mut did,
                std::ptr::null_mut(),
                0,
                &mut req_size,
                std::ptr::null_mut(),
            );
        }
        if !(8..=2048).contains(&req_size) {
            continue;
        }
        let mut buf = vec![0u8; req_size as usize];
        // SP_DEVICE_INTERFACE_DETAIL_DATA_W.cbSize is 8 on 64-bit Windows, 6 on 32-bit
        let cb_detail: u32 = if std::mem::size_of::<usize>() == 8 { 8 } else { 6 };
        buf[..4].copy_from_slice(&cb_detail.to_le_bytes());

        if unsafe {
            SetupDiGetDeviceInterfaceDetailW(
                hdev,
                &mut did,
                buf.as_mut_ptr(),
                req_size,
                std::ptr::null_mut(),
                std::ptr::null_mut(),
            )
        } == 0
        {
            continue;
        }

        let path_ptr = unsafe { buf.as_ptr().add(4) as *const u16 };
        let hbat = unsafe {
            CreateFileW(
                path_ptr,
                GENERIC_READ | GENERIC_WRITE,
                FILE_SHARE_READ | FILE_SHARE_WRITE,
                std::ptr::null_mut(),
                OPEN_EXISTING,
                0,
                std::ptr::null_mut(),
            )
        };
        if hbat == INVALID_HANDLE_VALUE || hbat.is_null() {
            continue;
        }

        let wait_ms = 0u32;
        let mut tag = 0u32;
        let mut returned = 0u32;
        let got_tag = unsafe {
            DeviceIoControl(
                hbat,
                IOCTL_BATTERY_QUERY_TAG,
                &wait_ms as *const u32 as *const c_void,
                4,
                &mut tag as *mut u32 as *mut c_void,
                4,
                &mut returned,
                std::ptr::null_mut(),
            )
        };
        if got_tag != 0 && tag != 0 {
            let bqi = BatteryQueryInformation {
                battery_tag: tag,
                information_level: BATTERY_INFORMATION_LEVEL,
                at_rate: 0,
            };
            let mut bi: BatteryInformation = unsafe { std::mem::zeroed() };
            let got_info = unsafe {
                DeviceIoControl(
                    hbat,
                    IOCTL_BATTERY_QUERY_INFORMATION,
                    &bqi as *const BatteryQueryInformation as *const c_void,
                    std::mem::size_of::<BatteryQueryInformation>() as u32,
                    &mut bi as *mut BatteryInformation as *mut c_void,
                    std::mem::size_of::<BatteryInformation>() as u32,
                    &mut returned,
                    std::ptr::null_mut(),
                )
            };
            if got_info != 0 && bi.designed_capacity > 0 && bi.full_charged_capacity > 0 {
                total_design += bi.designed_capacity as u64;
                total_full += bi.full_charged_capacity as u64;
            }
        }
        unsafe {
            CloseHandle(hbat);
        }
    }

    unsafe {
        SetupDiDestroyDeviceInfoList(hdev);
    }

    if total_design > 0 && total_full > 0 {
        let pct = ((total_full as f64 / total_design as f64) * 1000.0).round() / 10.0;
        Some((pct.clamp(0.0, 100.0), total_design, total_full))
    } else {
        None
    }
}

#[cfg(not(target_os = "windows"))]
pub fn read_battery_health() -> Option<(f64, u64, u64)> {
    None
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn app_settings_round_trips_on_disk() {
        let dir = std::env::temp_dir().join(format!("xisura-settings-test-{}", std::process::id()));
        let _ = std::fs::remove_dir_all(&dir);
        let s = AppSettings {
            startup: false,
            remember_size: true,
            keep_on_exit: false,
            tray_theme: "light".to_owned(),
            auto_refresh_on_power: true,
            close_behavior: "hide".to_owned(),
            window_width: Some(1440),
            window_height: Some(900),
        };
        save_app_settings(&dir, &s).unwrap();
        let loaded = load_app_settings(&dir);
        assert_eq!(loaded.remember_size, true);
        assert_eq!(loaded.keep_on_exit, false);
        assert_eq!(loaded.tray_theme, "light");
        assert_eq!(loaded.close_behavior, "hide");
        assert_eq!(loaded.window_width, Some(1440));
        assert_eq!(loaded.window_height, Some(900));
        let _ = std::fs::remove_dir_all(&dir);
    }

    #[test]
    fn refresh_rates_and_power_mode_do_not_panic() {
        let rates = list_supported_refresh_rates();
        assert!(!rates.is_empty());
        let pm = get_windows_power_mode();
        assert!(matches!(pm.as_str(), "efficiency" | "balanced" | "performance"));
    }

    #[cfg(target_os = "windows")]
    #[test]
    fn battery_health_probe_does_not_panic() {
        if let Some((pct, design, full)) = read_battery_health() {
            assert!((0.0..=100.0).contains(&pct));
            assert!(design > 0 && full > 0);
        }
    }
}
