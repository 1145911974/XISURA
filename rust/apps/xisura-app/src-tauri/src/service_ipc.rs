use jiaolong_contracts::{
    ControlModeId, CpuBoostPolicy, CpuTuningPlan, FanControlMode, FanPlan, GpuTuningPlan,
    KeyboardEffect, KeyboardLightingPlan, MuxMode, PerformanceMode, QuickSettingKey,
    QuickSettingsState, TelemetrySnapshot, TurboBranchTier,
};
use serde::Serialize;
use serde_json::{json, Map, Value};
use std::collections::BTreeMap;
use std::io;
use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Mutex;
use std::time::{SystemTime, UNIX_EPOCH};

pub const SERVICE_PIPE_NAME: &str = r"\\.\pipe\Jiaolong.ControlCenter.v1";
const MAX_FRAME_BYTES: usize = 1_048_576;

static UUID_COUNTER: AtomicU64 = AtomicU64::new(1);

fn xorshift64(mut x: u64) -> u64 {
    if x == 0 {
        x = 0x9e37_79b9_7f4a_7c15;
    }
    x ^= x << 13;
    x ^= x >> 7;
    x ^= x << 17;
    x
}

pub fn new_uuid_v4() -> String {
    let now_ns = SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .unwrap_or_default()
        .as_nanos() as u64;
    let pid = std::process::id() as u64;
    let seq = UUID_COUNTER.fetch_add(1, Ordering::Relaxed);
    let mut s1 = xorshift64(now_ns ^ (pid << 32) ^ seq.wrapping_mul(0x517c_c1b7_2722_0a95));
    let mut s2 = xorshift64(s1.wrapping_add(0xd1b5_4a32_d192_ed03) ^ seq);
    s1 = xorshift64(s1 ^ now_ns.rotate_left(17));
    s2 = xorshift64(s2 ^ pid.rotate_right(7));
    let mut b = [0u8; 16];
    b[..8].copy_from_slice(&s1.to_le_bytes());
    b[8..].copy_from_slice(&s2.to_le_bytes());
    b[6] = (b[6] & 0x0f) | 0x40; // version 4
    b[8] = (b[8] & 0x3f) | 0x80; // variant 10xx
    format!(
        "{:02x}{:02x}{:02x}{:02x}-{:02x}{:02x}-{:02x}{:02x}-{:02x}{:02x}-{:02x}{:02x}{:02x}{:02x}{:02x}{:02x}",
        b[0], b[1], b[2], b[3], b[4], b[5], b[6], b[7],
        b[8], b[9], b[10], b[11], b[12], b[13], b[14], b[15]
    )
}

/// Howard Hinnant civil_from_days algorithm: exact UTC RFC-3339 timestamp with milliseconds.
pub fn format_rfc3339_utc(unix_secs: i64, millis: u32) -> String {
    let days = unix_secs.div_euclid(86_400);
    let sod = unix_secs.rem_euclid(86_400);
    let hour = sod / 3_600;
    let minute = (sod % 3_600) / 60;
    let second = sod % 60;

    let z = days + 719_468;
    let era = if z >= 0 { z } else { z - 146_096 } / 146_097;
    let doe = (z - era * 146_097) as u64; // [0, 146096]
    let yoe = (doe - doe / 1_460 + doe / 36_524 - doe / 146_096) / 365; // [0, 399]
    let y = yoe as i64 + era * 400;
    let doy = doe - (365 * yoe + yoe / 4 - yoe / 100); // [0, 365]
    let mp = (5 * doy + 2) / 153; // [0, 11]
    let d = doy - (153 * mp + 2) / 5 + 1; // [1, 31]
    let m = if mp < 10 { mp + 3 } else { mp - 9 }; // [1, 12]
    let year = y + if m <= 2 { 1 } else { 0 };
    format!(
        "{year:04}-{m:02}-{d:02}T{hour:02}:{minute:02}:{second:02}.{:03}Z",
        millis.min(999)
    )
}

fn now_rfc3339(offset_secs: i64) -> String {
    let dur = SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .unwrap_or_default();
    let secs = dur.as_secs() as i64 + offset_secs;
    format_rfc3339_utc(secs, dur.subsec_millis())
}

pub fn encode_frame(payload: &Value) -> io::Result<Vec<u8>> {
    let body = serde_json::to_vec(payload)
        .map_err(|e| io::Error::new(io::ErrorKind::InvalidData, e))?;
    if body.is_empty() || body.len() > MAX_FRAME_BYTES {
        return Err(io::Error::new(
            io::ErrorKind::InvalidData,
            "IPC frame size out of bounds",
        ));
    }
    let mut out = Vec::with_capacity(4 + body.len());
    out.extend_from_slice(&(body.len() as i32).to_le_bytes());
    out.extend_from_slice(&body);
    Ok(out)
}

pub fn decode_frame_body(body: &[u8]) -> io::Result<Value> {
    if body.is_empty() || body.len() > MAX_FRAME_BYTES {
        return Err(io::Error::new(
            io::ErrorKind::InvalidData,
            "IPC frame length invalid",
        ));
    }
    serde_json::from_slice(body).map_err(|e| io::Error::new(io::ErrorKind::InvalidData, e))
}

#[derive(Debug, Clone, Default, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct LiveCpuReadback {
    pub temperature_limit_c: Option<i32>,
    pub spl_watts: Option<i32>,
    pub sppt_watts: Option<i32>,
    pub max_frequency_mhz: Option<i32>,
    pub ac_max_frequency_mhz: Option<i32>,
    pub dc_max_frequency_mhz: Option<i32>,
    pub boost_enabled: Option<bool>,
    pub enabled_core_count: Option<i32>,
    pub installed_logical_processors: Option<i32>,
    pub negative_curve_optimizer: Option<i32>,
    pub pbo_scalar: Option<i32>,
    pub per_core_curve_optimizer: Option<BTreeMap<String, i32>>,
    pub stapm_watts: Option<f64>,
    pub fast_ppt_watts: Option<f64>,
    pub slow_ppt_watts: Option<f64>,
    pub ppt_watts: Option<f64>,
    pub vrm_current_ma: Option<i32>,
    pub tdc_current_ma: Option<i32>,
    pub edc_current_ma: Option<i32>,
    pub mp1_temperature_c: Option<i32>,
    pub rsmu_temperature_c: Option<i32>,
}

#[derive(Debug, Clone, Default, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct LiveGpuReadback {
    pub power_min_w: Option<i32>,
    pub power_max_w: Option<i32>,
    pub power_submitted_w: Option<i32>,
    pub clock_min_mhz: Option<i32>,
    pub clock_max_mhz: Option<i32>,
    pub clock_submitted_mhz: Option<i32>,
    pub core_offset_mhz: Option<i32>,
    pub mem_offset_mhz: Option<i32>,
    pub voltage_boost_percent: Option<u32>,
    pub vf_node_count: usize,
}

#[allow(dead_code)]
#[derive(Debug, Clone, Default)]
pub struct ServiceDeviceState {
    pub board_product: Option<String>,
    pub bios_version: Option<String>,
    pub cpu_model: Option<String>,
    pub gpu_name: Option<String>,
    pub performance_mode: Option<PerformanceMode>,
    pub strong_cooling: Option<bool>,
    pub mux_mode: Option<MuxMode>,
    pub quick_settings: Vec<(QuickSettingKey, bool)>,
    pub telemetry: Option<TelemetrySnapshot>,
    pub cpu_tuning: Option<LiveCpuReadback>,
    pub gpu_limits: Option<LiveGpuReadback>,
    pub support_state: Option<String>,
    pub device_reason: Option<String>,
}

#[cfg(target_os = "windows")]
struct RawPipeHandle(*mut std::ffi::c_void);

#[cfg(target_os = "windows")]
unsafe impl Send for RawPipeHandle {}

#[cfg(target_os = "windows")]
impl Drop for RawPipeHandle {
    fn drop(&mut self) {
        if !self.0.is_null() {
            unsafe {
                win32_pipe::CloseHandle(self.0);
            }
            self.0 = std::ptr::null_mut();
        }
    }
}

#[cfg(target_os = "windows")]
mod win32_pipe {
    use std::ffi::c_void;

    pub const GENERIC_READ: u32 = 0x8000_0000;
    pub const GENERIC_WRITE: u32 = 0x4000_0000;
    pub const OPEN_EXISTING: u32 = 3;
    pub const INVALID_HANDLE_VALUE: *mut c_void = -1isize as *mut c_void;
    pub const ERROR_FILE_NOT_FOUND: u32 = 2;
    pub const ERROR_PIPE_BUSY: u32 = 231;

    #[link(name = "kernel32")]
    unsafe extern "system" {
        pub fn CreateFileW(
            lp_file_name: *const u16,
            dw_desired_access: u32,
            dw_share_mode: u32,
            lp_security_attributes: *mut c_void,
            dw_creation_disposition: u32,
            dw_flags_and_attributes: u32,
            h_template_file: *mut c_void,
        ) -> *mut c_void;
        pub fn WaitNamedPipeW(lp_named_pipe_name: *const u16, n_time_out: u32) -> i32;
        pub fn ReadFile(
            h_file: *mut c_void,
            lp_buffer: *mut u8,
            n_number_of_bytes_to_read: u32,
            lp_number_of_bytes_read: *mut u32,
            lp_overlapped: *mut c_void,
        ) -> i32;
        pub fn WriteFile(
            h_file: *mut c_void,
            lp_buffer: *const u8,
            n_number_of_bytes_to_write: u32,
            lp_number_of_bytes_written: *mut u32,
            lp_overlapped: *mut c_void,
        ) -> i32;
        pub fn CloseHandle(h_object: *mut c_void) -> i32;
        pub fn GetLastError() -> u32;
    }
}

#[cfg(target_os = "windows")]
impl RawPipeHandle {
    fn open(pipe_name: &str) -> io::Result<Self> {
        let wide: Vec<u16> = pipe_name.encode_utf16().chain(Some(0)).collect();
        for attempt in 0..6 {
            let h = unsafe {
                win32_pipe::CreateFileW(
                    wide.as_ptr(),
                    win32_pipe::GENERIC_READ | win32_pipe::GENERIC_WRITE,
                    0,
                    std::ptr::null_mut(),
                    win32_pipe::OPEN_EXISTING,
                    0,
                    std::ptr::null_mut(),
                )
            };
            if h != win32_pipe::INVALID_HANDLE_VALUE && !h.is_null() {
                return Ok(Self(h));
            }
            let err = unsafe { win32_pipe::GetLastError() };
            if (err == win32_pipe::ERROR_PIPE_BUSY || err == win32_pipe::ERROR_FILE_NOT_FOUND)
                && attempt < 5
            {
                if err == win32_pipe::ERROR_PIPE_BUSY {
                    unsafe {
                        win32_pipe::WaitNamedPipeW(wide.as_ptr(), 500);
                    }
                } else {
                    std::thread::sleep(std::time::Duration::from_millis(120));
                }
                continue;
            }
            return Err(io::Error::from_raw_os_error(err as i32));
        }
        Err(io::Error::new(io::ErrorKind::TimedOut, "核心服务管道繁忙"))
    }

    fn read_exact(&self, buf: &mut [u8]) -> io::Result<()> {
        let mut offset = 0;
        while offset < buf.len() {
            let mut got = 0u32;
            let ok = unsafe {
                win32_pipe::ReadFile(
                    self.0,
                    buf[offset..].as_mut_ptr(),
                    (buf.len() - offset) as u32,
                    &mut got,
                    std::ptr::null_mut(),
                )
            };
            if ok == 0 {
                return Err(io::Error::last_os_error());
            }
            if got == 0 {
                return Err(io::Error::new(
                    io::ErrorKind::UnexpectedEof,
                    "核心服务管道已断开",
                ));
            }
            offset += got as usize;
        }
        Ok(())
    }

    fn write_all(&self, buf: &[u8]) -> io::Result<()> {
        let mut offset = 0;
        while offset < buf.len() {
            let mut sent = 0u32;
            let ok = unsafe {
                win32_pipe::WriteFile(
                    self.0,
                    buf[offset..].as_ptr(),
                    (buf.len() - offset) as u32,
                    &mut sent,
                    std::ptr::null_mut(),
                )
            };
            if ok == 0 {
                return Err(io::Error::last_os_error());
            }
            if sent == 0 {
                return Err(io::Error::new(
                    io::ErrorKind::WriteZero,
                    "写入核心服务管道失败",
                ));
            }
            offset += sent as usize;
        }
        Ok(())
    }

    fn write_msg(&self, msg: &Value) -> io::Result<()> {
        let frame = encode_frame(msg)?;
        self.write_all(&frame)
    }

    fn read_msg(&self) -> io::Result<Value> {
        let mut len_buf = [0u8; 4];
        self.read_exact(&mut len_buf)?;
        let len = i32::from_le_bytes(len_buf);
        if len <= 0 || len as usize > MAX_FRAME_BYTES {
            return Err(io::Error::new(
                io::ErrorKind::InvalidData,
                "核心服务返回了无效帧长度",
            ));
        }
        let mut body = vec![0u8; len as usize];
        self.read_exact(&mut body)?;
        decode_frame_body(&body)
    }
}

#[cfg(target_os = "windows")]
struct PipeSession {
    handle: RawPipeHandle,
    client_session_id: Option<String>,
    protocol_minor: u16,
}

#[cfg(not(target_os = "windows"))]
struct PipeSession;

pub struct ServiceIpcClient {
    pipe_name: String,
    session: Mutex<Option<PipeSession>>,
}

impl Default for ServiceIpcClient {
    fn default() -> Self {
        Self::new(SERVICE_PIPE_NAME)
    }
}

impl ServiceIpcClient {
    pub fn new(pipe_name: impl Into<String>) -> Self {
        Self {
            pipe_name: pipe_name.into(),
            session: Mutex::new(None),
        }
    }

    #[cfg(not(target_os = "windows"))]
    pub fn ensure_connected(&self) -> Result<(), String> {
        Err("当前系统不支持 Windows 命名管道".to_owned())
    }

    #[cfg(target_os = "windows")]
    fn open_and_handshake(pipe_name: &str) -> Result<PipeSession, String> {
        let handle = RawPipeHandle::open(pipe_name)
            .map_err(|e| format!("无法连接 JiaolongControlService ({e})"))?;
        let hello = json!({
            "kind": "hello",
            "protocolVersion": { "major": 1, "minor": 1 },
            "messageId": new_uuid_v4(),
            "sentAtUtc": now_rfc3339(0),
            "clientVersion": "2.0.0"
        });
        handle
            .write_msg(&hello)
            .map_err(|e| format!("协议握手发送失败: {e}"))?;
        let ack = handle
            .read_msg()
            .map_err(|e| format!("协议握手响应失败: {e}"))?;
        if ack.get("kind").and_then(Value::as_str) != Some("helloAck") {
            return Err("核心服务握手响应无效".to_owned());
        }
        let major = ack
            .pointer("/protocolVersion/major")
            .and_then(Value::as_u64)
            .unwrap_or(0);
        if major != 1 {
            return Err(format!("不支持的核心服务协议版本: v{major}"));
        }
        let minor = ack
            .pointer("/protocolVersion/minor")
            .and_then(Value::as_u64)
            .unwrap_or(0)
            .min(1) as u16;

        let mut sess = PipeSession {
            handle,
            client_session_id: None,
            protocol_minor: minor,
        };

        if minor >= 1 {
            match Self::begin_session_on(&sess) {
                Ok(Some(id)) => sess.client_session_id = Some(id),
                Ok(None) | Err(_) => {
                    // Attempt automatic self-heal reset once for stale crash sessions.
                    let _ = Self::send_raw(&sess, "resetClientSession", json!({}), 15);
                    if let Ok(Some(id)) = Self::begin_session_on(&sess) {
                        sess.client_session_id = Some(id);
                    }
                }
            }
        }
        Ok(sess)
    }

    #[cfg(target_os = "windows")]
    fn send_raw(
        sess: &PipeSession,
        operation: &str,
        payload: Value,
        timeout_secs: i64,
    ) -> Result<(String, Value), String> {
        let op_id = new_uuid_v4();
        let req = json!({
            "kind": "request",
            "protocolVersion": { "major": 1, "minor": sess.protocol_minor },
            "messageId": new_uuid_v4(),
            "sentAtUtc": now_rfc3339(0),
            "operationId": op_id,
            "operation": operation,
            "deadlineUtc": now_rfc3339(timeout_secs),
            "payload": payload
        });
        sess.handle
            .write_msg(&req)
            .map_err(|e| format!("PIPE_IO:{e}"))?;
        // Skip any interleaved event frames until matching response arrives.
        for _ in 0..32 {
            let env = sess.handle.read_msg().map_err(|e| format!("PIPE_IO:{e}"))?;
            let kind = env.get("kind").and_then(Value::as_str).unwrap_or("");
            if kind == "event" || kind == "pong" {
                continue;
            }
            if kind != "response" {
                return Err(format!("收到意外消息类型: {kind}"));
            }
            let status = env.get("status").and_then(Value::as_str).unwrap_or("error");
            if status != "success" {
                let code = env
                    .pointer("/error/code")
                    .and_then(Value::as_str)
                    .unwrap_or("serviceError");
                let msg = env
                    .pointer("/error/message")
                    .and_then(Value::as_str)
                    .unwrap_or("");
                return Err(friendly_service_error(code, msg));
            }
            let resp_payload = env.get("payload").cloned().unwrap_or(Value::Null);
            return Ok((op_id, resp_payload));
        }
        Err("等待核心服务响应超时".to_owned())
    }

    #[cfg(target_os = "windows")]
    fn begin_session_on(sess: &PipeSession) -> Result<Option<String>, String> {
        let (_, payload) = Self::send_raw(sess, "beginClientSession", json!({}), 15)?;
        let sid = payload
            .pointer("/clientSession/sessionId")
            .and_then(Value::as_str)
            .map(ToOwned::to_owned);
        Ok(sid)
    }

    #[cfg(target_os = "windows")]
    #[allow(dead_code)]
    pub fn ensure_connected(&self) -> Result<(), String> {
        let mut guard = self.session.lock().unwrap();
        if guard.is_none() {
            *guard = Some(Self::open_and_handshake(&self.pipe_name)?);
        }
        Ok(())
    }

    #[cfg(target_os = "windows")]
    pub fn reconnect(&self) -> Result<(), String> {
        let mut guard = self.session.lock().unwrap();
        *guard = None;
        *guard = Some(Self::open_and_handshake(&self.pipe_name)?);
        Ok(())
    }

    #[cfg(not(target_os = "windows"))]
    pub fn reconnect(&self) -> Result<(), String> {
        Err("当前系统不支持 Windows 命名管道".to_owned())
    }

    #[cfg(target_os = "windows")]
    pub fn end_session(&self, keep_changes: bool) {
        let mut guard = self.session.lock().unwrap();
        if let Some(sess) = guard.take() {
            if let Some(sid) = sess.client_session_id.as_deref() {
                let _ = Self::send_raw(
                    &sess,
                    "endClientSession",
                    json!({ "sessionId": sid, "keepChanges": keep_changes }),
                    15,
                );
            }
        }
    }

    #[cfg(not(target_os = "windows"))]
    pub fn end_session(&self, _keep_changes: bool) {}

    #[cfg(target_os = "windows")]
    fn request(&self, operation: &str, payload: Value, timeout_secs: i64) -> Result<Value, String> {
        let mut guard = self.session.lock().unwrap();
        for attempt in 0..2 {
            if guard.is_none() {
                *guard = Some(Self::open_and_handshake(&self.pipe_name)?);
            }
            let sess = guard.as_ref().unwrap();
            match Self::send_raw(sess, operation, payload.clone(), timeout_secs) {
                Ok((_, res)) => return Ok(res),
                Err(e) if e.starts_with("PIPE_IO:") && attempt == 0 => {
                    *guard = None;
                    continue;
                }
                Err(e) => {
                    if e.starts_with("PIPE_IO:") {
                        *guard = None;
                        return Err(e.trim_start_matches("PIPE_IO:").to_owned());
                    }
                    return Err(e);
                }
            }
        }
        Err("无法连接到 JiaolongControlService".to_owned())
    }

    #[cfg(target_os = "windows")]
    fn exec_command(&self, cmd: Value) -> Result<Value, String> {
        let mut guard = self.session.lock().unwrap();
        for attempt in 0..2 {
            if guard.is_none() {
                *guard = Some(Self::open_and_handshake(&self.pipe_name)?);
            }
            let sess = guard.as_ref().unwrap();
            let op_id = new_uuid_v4();
            let ordered_cmd = order_command_payload(cmd.clone(), &op_id, sess.client_session_id.as_deref());
            let req = json!({
                "kind": "request",
                "protocolVersion": { "major": 1, "minor": sess.protocol_minor },
                "messageId": new_uuid_v4(),
                "sentAtUtc": now_rfc3339(0),
                "operationId": op_id,
                "operation": "executeCommand",
                "deadlineUtc": now_rfc3339(15),
                "payload": ordered_cmd
            });
            if let Err(e) = sess.handle.write_msg(&req) {
                *guard = None;
                if attempt == 0 {
                    continue;
                }
                return Err(format!("命令发送失败: {e}"));
            }
            let env = match read_response_skipping_events(&sess.handle) {
                Ok(v) => v,
                Err(e) => {
                    *guard = None;
                    if attempt == 0 {
                        continue;
                    }
                    return Err(format!("命令响应失败: {e}"));
                }
            };
            let status = env.get("status").and_then(Value::as_str).unwrap_or("error");
            if status != "success" {
                let code = env
                    .pointer("/error/code")
                    .and_then(Value::as_str)
                    .unwrap_or("serviceError");
                let msg = env
                    .pointer("/error/message")
                    .and_then(Value::as_str)
                    .unwrap_or("");
                return Err(friendly_service_error(code, msg));
            }
            let result = env.get("payload").cloned().unwrap_or(Value::Null);
            let state = result
                .get("state")
                .and_then(Value::as_str)
                .unwrap_or("applied");
            let err_obj = result.get("error").filter(|v| !v.is_null());
            if err_obj.is_some()
                || matches!(state, "rejected" | "rolledBack" | "recoveryRequired")
            {
                let code = err_obj
                    .and_then(|e| e.get("code"))
                    .and_then(Value::as_str)
                    .unwrap_or(state);
                let msg = err_obj
                    .and_then(|e| e.get("message"))
                    .and_then(Value::as_str)
                    .unwrap_or("");
                return Err(friendly_service_error(code, msg));
            }
            return Ok(result);
        }
        Err("命令执行失败".to_owned())
    }

    #[cfg(not(target_os = "windows"))]
    fn exec_command(&self, _cmd: Value) -> Result<Value, String> {
        Err("当前系统不支持 Windows 命名管道".to_owned())
    }

    #[cfg(target_os = "windows")]
    pub fn get_device_state(&self) -> Result<ServiceDeviceState, String> {
        let payload = self.request("getDeviceState", json!({}), 10)?;
        Ok(parse_device_state(&payload))
    }

    #[cfg(not(target_os = "windows"))]
    pub fn get_device_state(&self) -> Result<ServiceDeviceState, String> {
        Err("当前系统不支持 Windows 命名管道".to_owned())
    }

    #[cfg(target_os = "windows")]
    pub fn get_snapshot(&self) -> Result<TelemetrySnapshot, String> {
        let payload = self.request("getSnapshot", json!({}), 10)?;
        Ok(parse_hardware_snapshot(&payload))
    }

    #[cfg(not(target_os = "windows"))]
    pub fn get_snapshot(&self) -> Result<TelemetrySnapshot, String> {
        Err("当前系统不支持 Windows 命名管道".to_owned())
    }

    pub fn set_performance_mode(&self, mode: PerformanceMode) -> Result<(), String> {
        let _ = self.exec_command(build_set_performance_mode_cmd(mode))?;
        Ok(())
    }

    pub fn apply_turbo_branch(&self, tier: TurboBranchTier) -> Result<(), String> {
        let cmd = match tier {
            TurboBranchTier::Standard => build_set_performance_mode_cmd(PerformanceMode::Turbo),
            TurboBranchTier::Quiet => json!({ "type": "applyTurboBranch", "tier": "quiet" }),
            TurboBranchTier::Extreme => json!({ "type": "applyTurboBranch", "tier": "extreme" }),
        };
        let _ = self.exec_command(cmd)?;
        Ok(())
    }

    pub fn set_strong_cooling(&self, enabled: bool) -> Result<(), String> {
        let _ = self.exec_command(json!({
            "type": "setStrongCooling",
            "enabled": enabled
        }))?;
        Ok(())
    }

    pub fn apply_fan_plan(&self, plan: &FanPlan) -> Result<(), String> {
        match plan.mode {
            FanControlMode::StrongCooling => self.set_strong_cooling(true),
            FanControlMode::Auto => {
                if let Some(max_rpm) = plan.max_rpm {
                    let pts = encode_fan_points(&plan.cpu_curve);
                    let _ = self.exec_command(json!({
                        "type": "setFanControl",
                        "plan": {
                            "strategy": "Auto",
                            "points": pts,
                            "maximumRpm": max_rpm
                        },
                        "riskConfirmed": true
                    }))?;
                    Ok(())
                } else {
                    let _ = self.exec_command(json!({
                        "type": "releaseFanControl",
                        "reason": "userRequested"
                    }))?;
                    Ok(())
                }
            }
            FanControlMode::Fixed => {
                let pts = encode_fan_points(&plan.cpu_curve);
                let _ = self.exec_command(json!({
                    "type": "setFanControl",
                    "plan": {
                        "strategy": "Fixed",
                        "points": pts,
                        "fixedRpm": plan.fixed_rpm.unwrap_or(3000)
                    },
                    "riskConfirmed": true
                }))?;
                Ok(())
            }
            FanControlMode::Curve => {
                let cpu_pts = encode_fan_points(&plan.cpu_curve);
                let gpu_pts = encode_fan_points(&plan.gpu_curve);
                let _ = self.exec_command(json!({
                    "type": "setFanControl",
                    "plan": {
                        "strategy": "Curve",
                        "points": cpu_pts,
                        "gpuPoints": gpu_pts
                    },
                    "riskConfirmed": true
                }))?;
                Ok(())
            }
        }
    }

    pub fn apply_cpu_tuning(&self, plan: &CpuTuningPlan) -> Result<(), String> {
        let boost_enabled = plan.boost_policy != CpuBoostPolicy::Disabled;
        let _ = self.exec_command(json!({
            "type": "setCpuTuning",
            "plan": {
                "temperatureLimitC": plan.temp_limit_c,
                "splWatts": plan.spl_watts,
                "spptWatts": plan.sppt_watts,
                "boostEnabled": boost_enabled,
                "negativeCurveOptimizer": plan.all_core_curve,
                "advanced": {
                    "pboScalar": plan.pbo_scalar,
                    "curveOptimizerAll": plan.all_core_curve
                }
            },
            "riskConfirmed": true
        }))?;
        Ok(())
    }

    pub fn set_mux_mode(&self, mode: MuxMode) -> Result<(), String> {
        let _ = self.exec_command(json!({
            "type": "setMuxMode",
            "mode": mux_to_wire(mode),
            "userConfirmedRestartImpact": true
        }))?;
        Ok(())
    }

    pub fn apply_gpu_tuning(
        &self,
        plan: &GpuTuningPlan,
        current_mux: Option<MuxMode>,
    ) -> Result<(), String> {
        if plan.power_limit_w > 0 {
            let _ = self.exec_command(json!({
                "type": "setGpuPowerLimit",
                "watts": plan.power_limit_w,
                "riskConfirmed": true
            }))?;
        }
        let _ = self.exec_command(json!({
            "type": "setGpuFrequencyLimit",
            "megahertz": plan.core_clock_cap_mhz,
            "riskConfirmed": true
        }))?;
        if plan.core_offset_mhz != 0 {
            let _ = self.exec_command(json!({
                "type": "setGpuCoreOffset",
                "expectedOffsetKhz": 0,
                "offsetKhz": plan.core_offset_mhz * 1000,
                "riskConfirmed": true
            }))?;
        }
        if plan.mem_offset_mhz != 0 {
            let _ = self.exec_command(json!({
                "type": "setGpuMemoryOffset",
                "expectedOffsetKhz": 0,
                "offsetKhz": plan.mem_offset_mhz * 1000,
                "riskConfirmed": true
            }))?;
        }
        if current_mux != Some(plan.mux_mode) {
            self.set_mux_mode(plan.mux_mode)?;
        }
        Ok(())
    }

    pub fn apply_lighting(&self, plan: &KeyboardLightingPlan) -> Result<(), String> {
        let (r, g, b) = parse_hex_rgb(&plan.color_hex);
        let effect = match plan.effect {
            KeyboardEffect::Static | KeyboardEffect::Off => "Static",
            KeyboardEffect::Breathing => "Gradient",
            KeyboardEffect::Wave => "Cycle",
        };
        let brightness = if plan.effect == KeyboardEffect::Off {
            0
        } else {
            plan.brightness_percent.min(100)
        };
        let level = ((brightness + 16) / 33).min(3);
        let _ = self.exec_command(json!({
            "type": "setKeyboardLighting",
            "plan": {
                "effect": effect,
                "brightness": brightness,
                "brightnessLevel": level,
                "red": r,
                "green": g,
                "blue": b,
                "logoEnabled": plan.lid_logo_enabled,
                "speed": 1.0
            },
            "preview": false
        }))?;
        let _ = self.exec_command(json!({
            "type": "setLidLogo",
            "enabled": plan.lid_logo_enabled
        }))?;
        Ok(())
    }

    pub fn set_quick_setting(&self, key: QuickSettingKey, enabled: bool) -> Result<(), String> {
        let kind = quick_setting_to_wire(key);
        let _ = self.exec_command(json!({
            "type": "setQuickSetting",
            "setting": kind,
            "enabled": enabled
        }))?;
        Ok(())
    }

    pub fn turn_off_display(&self) -> Result<(), String> {
        let _ = self.exec_command(json!({
            "type": "setQuickSetting",
            "setting": "displayOff",
            "enabled": true
        }))?;
        Ok(())
    }

    pub fn submit_cpu_smu_limit(&self, field: &str, value: i32) -> Result<(), String> {
        let _ = self.exec_command(json!({
            "type": "submitCpuSmuLimit",
            "field": field,
            "value": value,
            "riskConfirmed": true
        }))?;
        Ok(())
    }

    pub fn apply_advanced_cpu_limits(&self, advanced: Value) -> Result<(), String> {
        let _ = self.exec_command(json!({
            "type": "setCpuTuning",
            "plan": {
                "advanced": advanced
            },
            "riskConfirmed": true
        }))?;
        Ok(())
    }

    pub fn set_gpu_frequency_limit(&self, megahertz: Option<i32>) -> Result<(), String> {
        let _ = self.exec_command(json!({
            "type": "setGpuFrequencyLimit",
            "megahertz": megahertz,
            "riskConfirmed": true
        }))?;
        Ok(())
    }

    pub fn set_gpu_voltage_boost(&self, expected_percent: u32, percent: u32) -> Result<(), String> {
        let _ = self.exec_command(json!({
            "type": "setGpuVoltageBoost",
            "expectedPercent": expected_percent,
            "percent": percent,
            "riskConfirmed": true
        }))?;
        Ok(())
    }

    pub fn set_gpu_voltage_lock(&self, millivolts: i32) -> Result<(), String> {
        let _ = self.exec_command(json!({
            "type": "setGpuVoltageLock",
            "millivolts": millivolts,
            "riskConfirmed": true
        }))?;
        Ok(())
    }

    pub fn reset_gpu_vf_curve(&self) -> Result<(), String> {
        let _ = self.set_gpu_frequency_limit(None);
        let _ = self.exec_command(json!({
            "type": "setGpuCoreOffset",
            "expectedOffsetKhz": 0,
            "offsetKhz": 0,
            "riskConfirmed": true
        }));
        let _ = self.exec_command(json!({
            "type": "setGpuMemoryOffset",
            "expectedOffsetKhz": 0,
            "offsetKhz": 0,
            "riskConfirmed": true
        }));
        Ok(())
    }
}

/// Ensures `"type"` is strictly the first JSON key so .NET System.Text.Json
/// `[JsonPolymorphic]` discriminator deserialization always succeeds.
pub fn order_command_payload(cmd: Value, op_id: &str, session_id: Option<&str>) -> Value {
    let Some(src) = cmd.as_object() else {
        return cmd;
    };
    let mut out = Map::new();
    if let Some(ty) = src.get("type") {
        out.insert("type".to_owned(), ty.clone());
    }
    out.insert("operationId".to_owned(), Value::String(op_id.to_owned()));
    if let Some(sid) = session_id {
        out.insert("clientSessionId".to_owned(), Value::String(sid.to_owned()));
    }
    for (k, v) in src {
        if k == "type" || k == "operationId" || k == "clientSessionId" {
            continue;
        }
        out.insert(k.clone(), v.clone());
    }
    Value::Object(out)
}

#[cfg(target_os = "windows")]
fn read_response_skipping_events(handle: &RawPipeHandle) -> io::Result<Value> {
    for _ in 0..32 {
        let env = handle.read_msg()?;
        let kind = env.get("kind").and_then(Value::as_str).unwrap_or("");
        if kind == "event" || kind == "pong" {
            continue;
        }
        return Ok(env);
    }
    Err(io::Error::new(
        io::ErrorKind::TimedOut,
        "等待命令响应超时",
    ))
}

pub fn build_set_performance_mode_cmd(mode: PerformanceMode) -> Value {
    let wire = match mode {
        PerformanceMode::Quiet => "quiet",
        PerformanceMode::Balanced => "balanced",
        PerformanceMode::Turbo => "turbo",
        PerformanceMode::Custom => "custom",
    };
    json!({
        "type": "setPerformanceMode",
        "mode": wire
    })
}

fn mux_to_wire(mode: MuxMode) -> &'static str {
    match mode {
        MuxMode::Hybrid => "hybrid",
        MuxMode::Discrete => "discrete",
        MuxMode::Integrated => "integrated",
    }
}

fn wire_to_mux(s: &str) -> Option<MuxMode> {
    match s.to_ascii_lowercase().as_str() {
        "hybrid" => Some(MuxMode::Hybrid),
        "discrete" => Some(MuxMode::Discrete),
        "integrated" => Some(MuxMode::Integrated),
        _ => None,
    }
}

fn wire_to_perf_mode(s: &str) -> Option<PerformanceMode> {
    match s.to_ascii_lowercase().as_str() {
        "quiet" => Some(PerformanceMode::Quiet),
        "balanced" => Some(PerformanceMode::Balanced),
        "turbo" => Some(PerformanceMode::Turbo),
        "custom" => Some(PerformanceMode::Custom),
        _ => None,
    }
}

pub fn quick_setting_to_wire(key: QuickSettingKey) -> &'static str {
    match key {
        QuickSettingKey::Wifi => "wifi",
        QuickSettingKey::Bluetooth => "bluetooth",
        QuickSettingKey::FnLock => "fnLock",
        QuickSettingKey::WinKeyLock => "winKey",
        QuickSettingKey::Touchpad => "touchpad",
        QuickSettingKey::LidLogo => "lidLogo",
        QuickSettingKey::StrongCooling => "strongCooling",
        QuickSettingKey::MicMute => "microphoneMute",
        QuickSettingKey::KeepAwake => "keepAwake",
        QuickSettingKey::OsdEnabled => "osd",
        QuickSettingKey::HighRefresh => "refreshRate",
        QuickSettingKey::AutoSchedule => "adaptiveMode",
        QuickSettingKey::KeyboardBacklight => "keyboardBacklight",
    }
}

fn wire_to_quick_setting(s: &str) -> Option<QuickSettingKey> {
    match s.to_ascii_lowercase().as_str() {
        "wifi" => Some(QuickSettingKey::Wifi),
        "bluetooth" => Some(QuickSettingKey::Bluetooth),
        "fnlock" => Some(QuickSettingKey::FnLock),
        "winkey" => Some(QuickSettingKey::WinKeyLock),
        "touchpad" => Some(QuickSettingKey::Touchpad),
        "lidlogo" => Some(QuickSettingKey::LidLogo),
        "strongcooling" => Some(QuickSettingKey::StrongCooling),
        "microphonemute" => Some(QuickSettingKey::MicMute),
        "keepawake" => Some(QuickSettingKey::KeepAwake),
        "osd" => Some(QuickSettingKey::OsdEnabled),
        "refreshrate" => Some(QuickSettingKey::HighRefresh),
        "adaptivemode" => Some(QuickSettingKey::AutoSchedule),
        "keyboardbacklight" => Some(QuickSettingKey::KeyboardBacklight),
        _ => None,
    }
}

fn encode_fan_points(points: &[jiaolong_contracts::FanCurvePoint]) -> Vec<Value> {
    points
        .iter()
        .map(|p| {
            json!({
                "temperatureC": p.temp_c,
                "percent": p.duty_percent
            })
        })
        .collect()
}

fn parse_hex_rgb(hex: &str) -> (u8, u8, u8) {
    let s = hex.trim().trim_start_matches('#');
    if s.len() >= 6 {
        let r = u8::from_str_radix(&s[0..2], 16).unwrap_or(56);
        let g = u8::from_str_radix(&s[2..4], 16).unwrap_or(168);
        let b = u8::from_str_radix(&s[4..6], 16).unwrap_or(255);
        (r, g, b)
    } else {
        (56, 168, 255)
    }
}

pub fn friendly_service_error(code: &str, msg: &str) -> String {
    let prefix = match code {
        "unauthorizedClient" => "权限不足（需以管理员身份连接核心服务）",
        "capabilityUnavailable" => "当前设备不支持或未解锁该功能",
        "validationFailed" => "参数校验未通过",
        "conflictDetected" => "存在另一控制台会话或状态冲突",
        "serviceUnavailable" => "核心服务暂不可用",
        "deadlineExceeded" => "核心服务响应超时",
        "rollbackFailed" | "recoveryRequired" => "硬件状态需恢复，请检查设备与服务",
        "cancelledBeforeApply" => "操作已被新请求打断",
        "rejected" => "核心服务拒绝了此次操作",
        "rolledBack" => "读回不一致，已安全回滚",
        _ => code,
    };
    if msg.is_empty() {
        prefix.to_owned()
    } else {
        format!("{prefix}：{msg}")
    }
}

pub fn parse_hardware_snapshot(v: &Value) -> TelemetrySnapshot {
    let f64_at = |k: &str| v.get(k).and_then(Value::as_f64);
    let u32_at = |k: &str| {
        v.get(k)
            .and_then(Value::as_f64)
            .filter(|n| n.is_finite() && *n >= 0.0)
            .map(|n| n.round() as u32)
    };
    let gb_to_mb = |k: &str| {
        v.get(k)
            .and_then(Value::as_f64)
            .filter(|n| n.is_finite() && *n >= 0.0)
            .map(|gb| (gb * 1024.0).round() as u64)
    };

    let gpu_power = f64_at("gpuPowerWatts").or_else(|| f64_at("gpuPowerRawWatts"));
    let gpu_voltage_mv = f64_at("gpuCoreVoltageVolts")
        .filter(|n| n.is_finite() && *n > 0.0)
        .map(|volts| (volts * 1000.0).round() as u32);
    let sys_used = f64_at("systemDriveUsedGb");
    let sys_total = f64_at("systemDriveTotalGb");
    let all_used = f64_at("allDrivesUsedGb");
    let all_total = f64_at("allDrivesTotalGb");
    let disk_usage_percent = all_used
        .zip(all_total)
        .filter(|(_, total)| *total > 0.0)
        .map(|(used, total)| ((used / total) * 1000.0).round() / 10.0);

    TelemetrySnapshot {
        captured_at_utc: v
            .get("capturedAtUtc")
            .and_then(Value::as_str)
            .unwrap_or("")
            .to_owned(),
        cpu_temp_c: f64_at("cpuTemperatureC"),
        cpu_usage_percent: f64_at("cpuUsagePercent"),
        cpu_freq_mhz: u32_at("cpuFrequencyMhz"),
        cpu_package_power_w: f64_at("cpuPowerWatts"),
        gpu_temp_c: f64_at("gpuTemperatureC"),
        gpu_usage_percent: f64_at("gpuUsagePercent"),
        gpu_power_w: gpu_power,
        gpu_vram_used_mb: gb_to_mb("gpuMemoryUsedGb"),
        gpu_vram_total_mb: gb_to_mb("gpuMemoryTotalGb"),
        gpu_core_clock_mhz: u32_at("gpuFrequencyMhz"),
        ram_used_mb: gb_to_mb("memoryUsedGb"),
        ram_total_mb: gb_to_mb("memoryTotalGb"),
        disk_usage_percent,
        battery_percent: v
            .get("batteryPercent")
            .and_then(Value::as_i64)
            .filter(|n| (0..=100).contains(n))
            .map(|n| n as u8),
        ac_power_connected: v.get("acPowerConnected").and_then(Value::as_bool),
        battery_health_percent: None,
        battery_design_mwh: None,
        battery_full_mwh: None,
        cpu_fan_rpm: u32_at("cpuFanRpm"),
        gpu_fan_rpm: u32_at("gpuFanRpm"),
        active_mode: None,
        strong_cooling_active: None,
        refresh_rate_hz: None,
        cpu_name: None,
        gpu_name: None,
        cpu_logical_cores: None,
        gpu_voltage_mv,
        gpu_pstate: v
            .get("gpuPerformanceState")
            .and_then(Value::as_str)
            .map(ToOwned::to_owned),
        system_drive_used_gb: sys_used,
        system_drive_total_gb: sys_total,
        all_drives_used_gb: all_used,
        all_drives_total_gb: all_total,
        device_model: None,
    }
}

pub fn parse_device_state(v: &Value) -> ServiceDeviceState {
    let mut quick_settings = Vec::new();
    if let Some(arr) = v
        .pointer("/controls/quickSettings")
        .and_then(Value::as_array)
    {
        for item in arr {
            let Some(kind_str) = item.get("setting").and_then(Value::as_str) else {
                continue;
            };
            let Some(enabled) = item.get("enabled").and_then(Value::as_bool) else {
                continue;
            };
            if let Some(key) = wire_to_quick_setting(kind_str) {
                quick_settings.push((key, enabled));
            }
        }
    }

    let telemetry = v
        .get("telemetry")
        .filter(|t| t.is_object())
        .map(parse_hardware_snapshot);
    let board_product = v
        .pointer("/capabilities/identity/boardProduct")
        .and_then(Value::as_str)
        .filter(|s| !s.is_empty())
        .map(ToOwned::to_owned);
    let cpu_model = v
        .pointer("/capabilities/identity/cpuModel")
        .and_then(Value::as_str)
        .filter(|s| !s.is_empty())
        .map(ToOwned::to_owned);
    let gpu_name = v
        .pointer("/capabilities/identity/gpuName")
        .and_then(Value::as_str)
        .filter(|s| !s.is_empty())
        .map(ToOwned::to_owned);
    let bios_version = v
        .pointer("/capabilities/identity/biosVersion")
        .and_then(Value::as_str)
        .filter(|s| !s.is_empty())
        .map(ToOwned::to_owned)
        .or_else(|| {
            v.pointer("/telemetry/biosVersion")
                .and_then(Value::as_str)
                .filter(|s| !s.is_empty())
                .map(ToOwned::to_owned)
        });

    let cpu_tuning = v.pointer("/controls/cpuTuning").and_then(Value::as_object).map(|c| {
        let i32_opt = |m: &Map<String, Value>, k: &str| {
            m.get(k).and_then(Value::as_i64).map(|n| n as i32)
        };
        let adv = c.get("advancedLimits").and_then(Value::as_object);
        let f64_adv = |k: &str| adv.and_then(|a| a.get(k)).and_then(Value::as_f64);
        let i32_adv = |k: &str| adv.and_then(|a| a.get(k)).and_then(Value::as_i64).map(|n| n as i32);
        let per_core = c
            .get("perCoreCurveOptimizer")
            .and_then(Value::as_object)
            .map(|m| {
                m.iter()
                    .filter_map(|(k, val)| val.as_i64().map(|n| (k.clone(), n as i32)))
                    .collect()
            });
        LiveCpuReadback {
            temperature_limit_c: i32_opt(c, "temperatureLimitC"),
            spl_watts: i32_opt(c, "splWatts"),
            sppt_watts: i32_opt(c, "spptWatts"),
            max_frequency_mhz: i32_opt(c, "maxFrequencyMhz"),
            ac_max_frequency_mhz: i32_opt(c, "acMaxFrequencyMhz"),
            dc_max_frequency_mhz: i32_opt(c, "dcMaxFrequencyMhz"),
            boost_enabled: c.get("boostEnabled").and_then(Value::as_bool),
            enabled_core_count: i32_opt(c, "enabledCoreCount"),
            installed_logical_processors: i32_opt(c, "installedLogicalProcessors"),
            negative_curve_optimizer: i32_opt(c, "negativeCurveOptimizer"),
            pbo_scalar: i32_opt(c, "pboScalar"),
            per_core_curve_optimizer: per_core,
            stapm_watts: f64_adv("stapmWatts"),
            fast_ppt_watts: f64_adv("fastPptWatts"),
            slow_ppt_watts: f64_adv("slowPptWatts"),
            ppt_watts: f64_adv("pptWatts"),
            vrm_current_ma: i32_adv("vrmCurrentMilliamps"),
            tdc_current_ma: i32_adv("tdcCurrentMilliamps"),
            edc_current_ma: i32_adv("edcCurrentMilliamps"),
            mp1_temperature_c: i32_adv("mp1TemperatureC"),
            rsmu_temperature_c: i32_adv("rsmuTemperatureC"),
        }
    });

    let gpu_limits = v.pointer("/controls").and_then(Value::as_object).map(|c| {
        let p_i32 = |ptr: &str| v.pointer(ptr).and_then(Value::as_i64).map(|n| n as i32);
        let core_khz = v.pointer("/controls/gpuVf/coreOffsetKhz").and_then(Value::as_i64);
        let mem_khz = v.pointer("/controls/gpuVf/memoryOffsetKhz").and_then(Value::as_i64);
        let boost = v
            .pointer("/controls/gpuVf/voltageBoostPercent")
            .and_then(Value::as_u64)
            .map(|n| n as u32);
        let vf_node_count = v
            .pointer("/controls/gpuVf/nodes")
            .and_then(Value::as_array)
            .map_or(0, Vec::len);
        let _ = c;
        LiveGpuReadback {
            power_min_w: p_i32("/controls/gpuPowerLimit/minimumWatts"),
            power_max_w: p_i32("/controls/gpuPowerLimit/maximumWatts"),
            power_submitted_w: p_i32("/controls/gpuPowerLimit/submittedWatts"),
            clock_min_mhz: p_i32("/controls/gpuClockLimit/minimumMhz"),
            clock_max_mhz: p_i32("/controls/gpuClockLimit/maximumMhz"),
            clock_submitted_mhz: p_i32("/controls/gpuClockLimit/submittedMhz"),
            core_offset_mhz: core_khz.map(|k| (k / 1000) as i32),
            mem_offset_mhz: mem_khz.map(|k| (k / 1000) as i32),
            voltage_boost_percent: boost,
            vf_node_count,
        }
    });

    let performance_mode = v
        .pointer("/controls/performanceMode")
        .and_then(Value::as_str)
        .and_then(wire_to_perf_mode);
    let strong_cooling = v
        .pointer("/controls/strongCooling")
        .and_then(Value::as_bool);
    let mux_mode = v
        .pointer("/controls/muxMode")
        .and_then(Value::as_str)
        .and_then(wire_to_mux);
    let support_state = v
        .pointer("/capabilities/supportState")
        .and_then(Value::as_str)
        .map(ToOwned::to_owned);
    let device_reason = v
        .pointer("/capabilities/reason")
        .and_then(Value::as_str)
        .map(ToOwned::to_owned);

    ServiceDeviceState {
        board_product,
        bios_version,
        cpu_model,
        gpu_name,
        performance_mode,
        strong_cooling,
        mux_mode,
        quick_settings,
        telemetry,
        cpu_tuning,
        gpu_limits,
        support_state,
        device_reason,
    }
}

pub fn apply_quick_settings_overlay(
    target: &mut QuickSettingsState,
    pairs: &[(QuickSettingKey, bool)],
) {
    for &(key, val) in pairs {
        target.values.insert(key, val);
    }
}

pub fn control_mode_from_perf(perf: PerformanceMode, fallback: ControlModeId) -> ControlModeId {
    match perf {
        PerformanceMode::Quiet => ControlModeId::Office,
        PerformanceMode::Balanced => ControlModeId::Gaming,
        PerformanceMode::Turbo => ControlModeId::Turbo,
        PerformanceMode::Custom => {
            if matches!(
                fallback,
                ControlModeId::Custom1 | ControlModeId::Custom2 | ControlModeId::Custom3
            ) {
                fallback
            } else {
                ControlModeId::Custom1
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn frame_codec_round_trips_json() {
        let msg = json!({
            "kind": "hello",
            "protocolVersion": { "major": 1, "minor": 1 },
            "clientVersion": "2.0.0"
        });
        let framed = encode_frame(&msg).unwrap();
        let len = i32::from_le_bytes(framed[..4].try_into().unwrap()) as usize;
        assert_eq!(len + 4, framed.len());
        let decoded = decode_frame_body(&framed[4..]).unwrap();
        assert_eq!(decoded, msg);
    }

    #[test]
    fn formats_known_rfc3339_timestamps() {
        assert_eq!(format_rfc3339_utc(0, 0), "1970-01-01T00:00:00.000Z");
        assert_eq!(format_rfc3339_utc(1_798_761_600, 123), "2027-01-01T00:00:00.123Z");
    }

    #[test]
    fn uuid_v4_has_expected_shape() {
        let u = new_uuid_v4();
        assert_eq!(u.len(), 36);
        assert_eq!(&u[8..9], "-");
        assert_eq!(&u[13..14], "-");
        assert_eq!(&u[14..15], "4");
        assert_eq!(&u[18..19], "-");
        assert_eq!(&u[23..24], "-");
    }

    #[test]
    fn parses_device_state_and_snapshot() {
        let v = json!({
            "capabilities": {
                "supportState": "ready",
                "identity": { "biosVersion": "V39" }
            },
            "controls": {
                "performanceMode": "balanced",
                "strongCooling": false,
                "muxMode": "hybrid",
                "quickSettings": [
                    { "setting": "osd", "enabled": true },
                    { "setting": "microphoneMute", "enabled": true },
                    { "setting": "winKey", "enabled": false }
                ]
            },
            "telemetry": {
                "capturedAtUtc": "2027-01-01T00:00:00Z",
                "cpuTemperatureC": 52.5,
                "gpuTemperatureC": 44.0,
                "cpuPowerWatts": 21,
                "gpuPowerWatts": 18.4,
                "gpuCoreVoltageVolts": 0.915,
                "gpuPerformanceState": "P0",
                "cpuFanRpm": 2400,
                "gpuFanRpm": 2450,
                "memoryUsedGb": 14.5,
                "memoryTotalGb": 32.0,
                "acPowerConnected": true,
                "batteryPercent": 96
            }
        });
        let ds = parse_device_state(&v);
        assert_eq!(ds.bios_version.as_deref(), Some("V39"));
        assert_eq!(ds.performance_mode, Some(PerformanceMode::Balanced));
        assert_eq!(ds.mux_mode, Some(MuxMode::Hybrid));
        assert_eq!(ds.quick_settings.len(), 3);
        let t = ds.telemetry.unwrap();
        assert_eq!(t.cpu_temp_c, Some(52.5));
        assert_eq!(t.gpu_voltage_mv, Some(915));
        assert_eq!(t.cpu_fan_rpm, Some(2400));
        assert_eq!(t.ram_total_mb, Some(32768));
    }

    #[test]
    fn command_payload_matches_csharp_contract() {
        let cmd = build_set_performance_mode_cmd(PerformanceMode::Turbo);
        assert_eq!(cmd["type"], "setPerformanceMode");
        assert_eq!(cmd["mode"], "turbo");
        let ordered = order_command_payload(cmd, "op-123", Some("sess-456"));
        let serialized = serde_json::to_string(&ordered).unwrap();
        assert!(serialized.starts_with(r#"{"type":"setPerformanceMode","#), "got {serialized}");
        let req = json!({
            "kind": "request",
            "protocolVersion": { "major": 1, "minor": 1 },
            "messageId": "m-1",
            "operation": "getDeviceState"
        });
        let req_str = serde_json::to_string(&req).unwrap();
        assert!(req_str.starts_with(r#"{"kind":"request","#), "got {req_str}");
        assert_eq!(quick_setting_to_wire(QuickSettingKey::OsdEnabled), "osd");
        assert_eq!(quick_setting_to_wire(QuickSettingKey::WinKeyLock), "winKey");
        assert_eq!(quick_setting_to_wire(QuickSettingKey::MicMute), "microphoneMute");
    }

    #[cfg(target_os = "windows")]
    #[test]
    fn live_service_pipe_handshake_read_only() {
        let client = ServiceIpcClient::default();
        match client.get_device_state() {
            Ok(ds) => {
                println!(
                    "LIVE_OK board={:?} bios={:?} mode={:?} mux={:?} cpu_temp={:?} cpu_fan={:?} gpu_fan={:?}",
                    ds.board_product,
                    ds.bios_version,
                    ds.performance_mode,
                    ds.mux_mode,
                    ds.telemetry.as_ref().and_then(|t| t.cpu_temp_c),
                    ds.telemetry.as_ref().and_then(|t| t.cpu_fan_rpm),
                    ds.telemetry.as_ref().and_then(|t| t.gpu_fan_rpm),
                );
                assert!(ds.bios_version.is_some());
                // Do not alter hardware on test exit
                client.end_session(true);
            }
            Err(e) => {
                panic!("Live service handshake failed: {e}");
            }
        }
    }
}
