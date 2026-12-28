use crate::HardwareError;

/// Exact AMD Dragon Range SMU register definitions matching C# `RyzenSmuProtocol`.
pub const DRAGON_RANGE_CODENAME: i32 = 28;
pub const MP1_COMMAND_ADDRESS: u32 = 0x03B1_0530;
pub const MP1_RESPONSE_ADDRESS: u32 = 0x03B1_057C;
pub const MP1_ARGUMENT_ADDRESS: u32 = 0x03B1_09C4;
pub const RAPHAEL_COMMAND_ADDRESS: u32 = 0x03B1_0524;
pub const RAPHAEL_RESPONSE_ADDRESS: u32 = 0x03B1_0570;
pub const RAPHAEL_ARGUMENT_ADDRESS: u32 = 0x03B1_0A40;
pub const SET_CURVE_OPTIMIZER_MP1_CMD: u32 = 0x36;
pub const SET_CURVE_OPTIMIZER_CMD: u32 = 0x07;
pub const GET_PBO_SCALAR_CMD: u32 = 0x6D;
pub const SET_PBO_SCALAR_CMD: u32 = 0x5B;

pub struct RyzenSmuProtocol;

impl RyzenSmuProtocol {
    pub fn encode_curve(value: i32) -> Result<u32, HardwareError> {
        if !(-50..=0).contains(&value) {
            return Err(HardwareError::InvalidValue(format!(
                "Curve Optimizer value {value} out of safe range -50..=0"
            )));
        }
        Ok(0x10_0000 - (-value) as u32)
    }

    pub fn encode_per_core_curve(core_index: u8, value: i32) -> Result<u32, HardwareError> {
        if core_index > 7 {
            return Err(HardwareError::InvalidValue(format!(
                "core index {core_index} out of range 0..=7"
            )));
        }
        if !(-50..=0).contains(&value) {
            return Err(HardwareError::InvalidValue(format!(
                "Curve Optimizer value {value} out of safe range -50..=0"
            )));
        }
        let encoded = (((if value < 0 { 1_048_576i32 } else { 0 }) + value) as u32) & 0xFFFF;
        Ok((((core_index / 8) as u32) << 28) | (((core_index % 8) as u32) << 20) | encoded)
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn encodes_curve_and_rejects_out_of_bounds() {
        assert_eq!(RyzenSmuProtocol::encode_curve(0).unwrap(), 0x10_0000);
        assert_eq!(RyzenSmuProtocol::encode_curve(-15).unwrap(), 0x10_0000 - 15);
        assert!(RyzenSmuProtocol::encode_curve(-51).is_err());
        assert!(RyzenSmuProtocol::encode_curve(1).is_err());
        assert!(RyzenSmuProtocol::encode_per_core_curve(8, -10).is_err());
        assert_eq!(
            RyzenSmuProtocol::encode_per_core_curve(3, -10).unwrap(),
            (3u32 << 20) | ((1_048_576 - 10) as u32 & 0xFFFF)
        );
    }
}
