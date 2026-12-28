use jiaolong_contracts::PerformanceMode;

pub const BOARD_MRID6_23: &str = "MRID6-23";
pub const MI_WMI_NAMESPACE: &str = r"root\WMI";
pub const MI_READ_TYPE: u8 = 250;
pub const MI_WRITE_TYPE: u8 = 251;
pub const MI_REQUEST_LEN: usize = 32;
pub const MI_RESPONSE_INDEX: usize = 4;

/// V39 EC target for maximum dual-fan strong cooling (matches C# `StrongCoolingEcTarget`).
pub const STRONG_COOLING_EC_TARGET: u8 = 68;

/// Exact MRID6-23 `MiInterface` method IDs verified from C# `MiHomeControlBindingFactory`.
#[repr(u8)]
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum MiMethodId {
    PerformanceMode = 8,
    MuxMode = 9,
    FnLock = 11,
    Touchpad = 12,
    FanSpeed = 13,
    LidLogo = 15,
    KeyboardMode = 16,
    KeyboardColor = 17,
    KeyboardBrightness = 18,
    StrongCooling = 20,
    CpuPower = 23,
}

/// Wire order on MRID6-23 is NOT the enum declaration order.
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

    pub fn build_read_request(method: MiMethodId) -> [u8; MI_REQUEST_LEN] {
        let mut req = [0u8; MI_REQUEST_LEN];
        req[1] = MI_READ_TYPE;
        req[3] = method as u8;
        req
    }

    pub fn build_write_request(method: MiMethodId, payload: &[u8]) -> [u8; MI_REQUEST_LEN] {
        let mut req = [0u8; MI_REQUEST_LEN];
        req[1] = MI_WRITE_TYPE;
        req[3] = method as u8;
        let max_len = payload.len().min(MI_REQUEST_LEN - 4);
        req[4..4 + max_len].copy_from_slice(&payload[..max_len]);
        req
    }
}

/// Exact MI method 23 payload codec matching C# `MiCpuPowerCodec`.
pub struct MiCpuPowerCodec;

impl MiCpuPowerCodec {
    pub fn encode_custom_mode(enabled: bool) -> [u8; 1] {
        [u8::from(enabled)]
    }

    pub fn encode_spl_watts(watts: u8) -> [u8; 2] {
        [2, watts]
    }

    pub fn encode_sppt_watts(watts: u8) -> [u8; 2] {
        [3, watts]
    }

    pub fn encode_temp_limit_c(temp_c: u8) -> [u8; 2] {
        [4, temp_c]
    }

    pub fn decode_custom_mode(response: &[u8]) -> Option<bool> {
        let b = *response.get(MI_RESPONSE_INDEX)?;
        (b <= 1).then_some(b == 1)
    }
}

pub struct WmiResponseParser;

impl WmiResponseParser {
    pub fn read_control_byte(response: &[u8]) -> Option<u8> {
        response.get(MI_RESPONSE_INDEX).copied()
    }

    /// Parses CPU/GPU fan RPM pair (little-endian u16 values starting at offset 4).
    pub fn read_fan_rpm_pair(response: &[u8]) -> (Option<u32>, Option<u32>) {
        if response.len() < 8 {
            return (None, None);
        }
        let cpu = u16::from_le_bytes([response[4], response[5]]) as u32;
        let gpu = u16::from_le_bytes([response[6], response[7]]) as u32;
        let valid = |v: u32| (1..=12_000).contains(&v).then_some(v);
        (valid(cpu), valid(gpu))
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn wire_codec_matches_mrid6_23_spec() {
        assert_eq!(MiPerformanceModeCodec::try_encode(PerformanceMode::Balanced), Some(0));
        assert_eq!(MiPerformanceModeCodec::try_encode(PerformanceMode::Turbo), Some(1));
        assert_eq!(MiPerformanceModeCodec::try_encode(PerformanceMode::Quiet), Some(2));
        assert_eq!(MiPerformanceModeCodec::try_encode(PerformanceMode::Custom), None);
        assert_eq!(MiPerformanceModeCodec::decode(0), Some(PerformanceMode::Balanced));
        assert_eq!(MiPerformanceModeCodec::decode(1), Some(PerformanceMode::Turbo));
        assert_eq!(MiPerformanceModeCodec::decode(2), Some(PerformanceMode::Quiet));
        assert_eq!(MiPerformanceModeCodec::decode(9), None);

        let req = MiPerformanceModeCodec::build_write_request(MiMethodId::PerformanceMode, &[1]);
        assert_eq!(req[1], 251);
        assert_eq!(req[3], 8);
        assert_eq!(req[4], 1);

        assert_eq!(MiCpuPowerCodec::encode_spl_watts(85), [2, 85]);
        assert_eq!(MiCpuPowerCodec::encode_sppt_watts(105), [3, 105]);
        assert_eq!(MiCpuPowerCodec::encode_temp_limit_c(92), [4, 92]);
        assert_eq!(MiCpuPowerCodec::decode_custom_mode(&[0, 0, 0, 0, 1]), Some(true));
        assert_eq!(MiCpuPowerCodec::decode_custom_mode(&[0, 0, 0, 0, 2]), None);

        let mut fan = [0u8; 8];
        fan[4..6].copy_from_slice(&3200u16.to_le_bytes());
        fan[6..8].copy_from_slice(&3350u16.to_le_bytes());
        assert_eq!(WmiResponseParser::read_fan_rpm_pair(&fan), (Some(3200), Some(3350)));
    }
}
