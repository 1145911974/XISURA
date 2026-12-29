use crate::HardwareError;
use jiaolong_contracts::{
    CapabilityEntry, CapabilityState, DeviceCapabilities, TelemetrySnapshot,
};
use std::process::Command;
use std::sync::Mutex;
use std::time::{Duration, Instant, SystemTime, UNIX_EPOCH};
use sysinfo::{Disks, System};

/// Real, read-only Windows telemetry reader.
/// Safe to run concurrently with the installed C# `JiaolongControlService` (zero WMI/EC writes).
pub struct WindowsReadOnlyTelemetryReader {
    sys: Mutex<System>,
    disks: Mutex<Disks>,
    include_nvidia_smi: bool,
    gpu_cache: Mutex<(Option<Instant>, GpuSample)>,
}

impl Default for WindowsReadOnlyTelemetryReader {
    fn default() -> Self {
        Self::new(true)
    }
}

impl WindowsReadOnlyTelemetryReader {
    pub fn new(include_nvidia_smi: bool) -> Self {
        let mut sys = System::new();
        sys.refresh_cpu_all();
        sys.refresh_memory();
        let disks = Disks::new_with_refreshed_list();
        Self {
            sys: Mutex::new(sys),
            disks: Mutex::new(disks),
            include_nvidia_smi,
            gpu_cache: Mutex::new((None, GpuSample::default())),
        }
    }

    pub fn read_snapshot(&self) -> Result<TelemetrySnapshot, HardwareError> {
        let (cpu_usage, cpu_freq_mhz, cpu_name, cpu_logical_cores, ram_used_mb, ram_total_mb) = {
            let mut sys = self.sys.lock().unwrap();
            sys.refresh_cpu_usage();
            sys.refresh_memory();
            let usage = sys.global_cpu_usage() as f64;
            let first_cpu = sys.cpus().first();
            let freq = first_cpu.map(|c| c.frequency() as u32);
            let name = first_cpu
                .map(|c| c.brand().trim().to_owned())
                .filter(|s| !s.is_empty());
            let logical = sys.cpus().len();
            let used = sys.used_memory() / (1024 * 1024);
            let total = sys.total_memory() / (1024 * 1024);
            (
                Some((usage * 10.0).round() / 10.0),
                freq,
                name,
                (logical > 0).then_some(logical as u32),
                Some(used),
                Some(total),
            )
        };

        let (
            disk_usage_percent,
            system_drive_used_gb,
            system_drive_total_gb,
            all_drives_used_gb,
            all_drives_total_gb,
        ) = {
            let mut disks = self.disks.lock().unwrap();
            disks.refresh(false);
            let mut total = 0u64;
            let mut avail = 0u64;
            let mut sys_total = 0u64;
            let mut sys_avail = 0u64;
            for d in disks.list() {
                let t = d.total_space();
                let a = d.available_space();
                total = total.saturating_add(t);
                avail = avail.saturating_add(a);
                let mount = d.mount_point().to_string_lossy().to_uppercase();
                if mount.starts_with("C:") {
                    sys_total = t;
                    sys_avail = a;
                }
            }
            let gb = |bytes: u64| ((bytes as f64 / 1_073_741_824.0) * 10.0).round() / 10.0;
            let pct = (total > 0).then(|| {
                let p = ((total - avail) as f64 / total as f64) * 100.0;
                (p * 10.0).round() / 10.0
            });
            (
                pct,
                (sys_total > 0).then(|| gb(sys_total.saturating_sub(sys_avail))),
                (sys_total > 0).then(|| gb(sys_total)),
                (total > 0).then(|| gb(total.saturating_sub(avail))),
                (total > 0).then(|| gb(total)),
            )
        };

        let (ac_power_connected, battery_percent) = read_power_status();
        let gpu = if self.include_nvidia_smi {
            self.read_gpu_cached()
        } else {
            GpuSample::default()
        };

        Ok(TelemetrySnapshot {
            captured_at_utc: now_utc_iso_approx(),
            cpu_temp_c: None, // Requires WMI/EC reader in writable service mode
            cpu_usage_percent: cpu_usage,
            cpu_freq_mhz,
            cpu_package_power_w: None,
            gpu_temp_c: gpu.temp_c,
            gpu_usage_percent: gpu.usage_percent,
            gpu_power_w: gpu.power_w,
            gpu_vram_used_mb: gpu.vram_used_mb,
            gpu_vram_total_mb: gpu.vram_total_mb,
            gpu_core_clock_mhz: gpu.core_clock_mhz,
            ram_used_mb,
            ram_total_mb,
            disk_usage_percent,
            battery_percent,
            ac_power_connected,
            battery_health_percent: None,
            battery_design_mwh: None,
            battery_full_mwh: None,
            cpu_fan_rpm: None,
            gpu_fan_rpm: None,
            active_mode: None,
            strong_cooling_active: None,
            refresh_rate_hz: None,
            cpu_name,
            gpu_name: gpu.name,
            cpu_logical_cores,
            gpu_voltage_mv: None,
            gpu_pstate: gpu.pstate,
            system_drive_used_gb,
            system_drive_total_gb,
            all_drives_used_gb,
            all_drives_total_gb,
            device_model: Some("MECHREVO 蛟龙 16 Pro".to_owned()),
        })
    }

    pub fn read_only_capabilities(&self) -> DeviceCapabilities {
        DeviceCapabilities {
            board_product: "MRID6-23".to_owned(),
            bios_version: "read-only-probe".to_owned(),
            items: vec![
                CapabilityEntry {
                    key: "telemetry".to_owned(),
                    state: CapabilityState::ReadOnly,
                    reason: Some("parallel safe mode (no EC/WMI writes)".to_owned()),
                },
                CapabilityEntry {
                    key: "performanceMode".to_owned(),
                    state: CapabilityState::ReadOnly,
                    reason: Some("isolated from installed C# service".to_owned()),
                },
            ],
        }
    }

    fn read_gpu_cached(&self) -> GpuSample {
        let mut cache = self.gpu_cache.lock().unwrap();
        if let Some(ts) = cache.0 {
            if ts.elapsed() < Duration::from_secs(2) {
                return cache.1.clone();
            }
        }
        let sample = read_nvidia_smi();
        *cache = (Some(Instant::now()), sample.clone());
        sample
    }
}

#[derive(Default, Clone)]
struct GpuSample {
    name: Option<String>,
    pstate: Option<String>,
    temp_c: Option<f64>,
    usage_percent: Option<f64>,
    power_w: Option<f64>,
    vram_used_mb: Option<u64>,
    vram_total_mb: Option<u64>,
    core_clock_mhz: Option<u32>,
}

fn read_nvidia_smi() -> GpuSample {
    let mut cmd = Command::new("nvidia-smi");
    cmd.args([
        "--query-gpu=temperature.gpu,utilization.gpu,power.draw,memory.used,memory.total,clocks.current.graphics,name,pstate",
        "--format=csv,noheader,nounits",
    ]);
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        const CREATE_NO_WINDOW: u32 = 0x0800_0000;
        cmd.creation_flags(CREATE_NO_WINDOW);
    }
    let output = cmd.output();
    let Ok(out) = output else {
        return GpuSample::default();
    };
    if !out.status.success() {
        return GpuSample::default();
    }
    let text = String::from_utf8_lossy(&out.stdout);
    let Some(first_line) = text.lines().next() else {
        return GpuSample::default();
    };
    let parts: Vec<&str> = first_line.split(',').map(str::trim).collect();
    if parts.len() < 6 {
        return GpuSample::default();
    }
    let pf = |s: &str| s.parse::<f64>().ok();
    let pu = |s: &str| s.parse::<u64>().ok();
    let name = parts.get(6).map(|s| (*s).to_owned()).filter(|s| !s.is_empty());
    let pstate = parts.get(7).map(|s| (*s).to_owned()).filter(|s| !s.is_empty());
    GpuSample {
        name,
        pstate,
        temp_c: pf(parts[0]),
        usage_percent: pf(parts[1]),
        power_w: pf(parts[2]),
        vram_used_mb: pu(parts[3]),
        vram_total_mb: pu(parts[4]),
        core_clock_mhz: parts[5].parse::<u32>().ok(),
    }
}

#[cfg(windows)]
fn read_power_status() -> (Option<bool>, Option<u8>) {
    use windows_sys::Win32::System::Power::{GetSystemPowerStatus, SYSTEM_POWER_STATUS};
    let mut status = SYSTEM_POWER_STATUS {
        ACLineStatus: 255,
        BatteryFlag: 255,
        BatteryLifePercent: 255,
        SystemStatusFlag: 0,
        BatteryLifeTime: 0,
        BatteryFullLifeTime: 0,
    };
    // SAFETY: valid mutable pointer to initialized SYSTEM_POWER_STATUS struct.
    let ok = unsafe { GetSystemPowerStatus(&mut status) };
    if ok == 0 {
        return (None, None);
    }
    let ac = match status.ACLineStatus {
        0 => Some(false),
        1 => Some(true),
        _ => None,
    };
    let pct = (status.BatteryLifePercent <= 100).then_some(status.BatteryLifePercent);
    (ac, pct)
}

#[cfg(not(windows))]
fn read_power_status() -> (Option<bool>, Option<u8>) {
    (None, None)
}

pub fn now_utc_iso_approx() -> String {
    let secs = SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .unwrap_or_default()
        .as_secs();
    format!("unix:{secs}")
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn read_only_windows_telemetry_returns_live_ram_and_cpu() {
        let reader = WindowsReadOnlyTelemetryReader::new(false);
        let snap = reader.read_snapshot().unwrap();
        assert!(snap.ram_total_mb.unwrap_or(0) > 0);
        assert!(snap.cpu_usage_percent.is_some());
    }
}
