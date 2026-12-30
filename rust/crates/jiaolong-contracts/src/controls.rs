use serde::{Deserialize, Serialize};
use std::collections::BTreeMap;
use thiserror::Error;

#[derive(Debug, Error, PartialEq, Eq)]
pub enum ValidationError {
    #[error("fan curve must have between 3 and 8 points, got {0}")]
    InvalidFanCurveLength(usize),
    #[error("fan curve temperature {0}C out of range 30..=95")]
    FanTempOutOfRange(u8),
    #[error("fan curve temperatures must be strictly increasing")]
    FanTempNotMonotonic,
    #[error("fan duty {0}% out of range 0..=100")]
    FanDutyOutOfRange(u8),
    #[error("fan RPM {0} out of range 1800..=5800")]
    FanRpmOutOfRange(u16),
    #[error("CPU power limit {0}W out of safe range {1}..={2}")]
    CpuPowerOutOfRange(u16, u16, u16),
    #[error("CPU temperature limit {0}C out of safe range 65..=100")]
    CpuTempLimitOutOfRange(u8),
    #[error("Curve Optimizer offset {0} out of safe range -50..=0")]
    CurveOptimizerOutOfRange(i16),
    #[error("PBO scalar {0} out of range 1..=10")]
    PboScalarOutOfRange(u8),
    #[error("GPU power limit {0}W out of range 45..=175")]
    GpuPowerOutOfRange(u16),
    #[error("keyboard brightness {0} out of range 0..=100")]
    BrightnessOutOfRange(u8),
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct FanCurvePoint {
    pub temp_c: u8,
    pub duty_percent: u8,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum FanControlMode {
    Auto,
    Fixed,
    Curve,
    StrongCooling,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct FanPlan {
    pub mode: FanControlMode,
    pub fixed_duty_percent: u8,
    #[serde(default)]
    pub max_rpm: Option<u16>,
    #[serde(default)]
    pub fixed_rpm: Option<u16>,
    pub cpu_curve: Vec<FanCurvePoint>,
    pub gpu_curve: Vec<FanCurvePoint>,
}

impl FanPlan {
    pub fn recommended_curve(bias: i8) -> Vec<FanCurvePoint> {
        let shift = |base: u8| base.saturating_add_signed(bias).min(100);
        vec![
            FanCurvePoint { temp_c: 40, duty_percent: shift(22) },
            FanCurvePoint { temp_c: 55, duty_percent: shift(36) },
            FanCurvePoint { temp_c: 68, duty_percent: shift(54) },
            FanCurvePoint { temp_c: 78, duty_percent: shift(72) },
            FanCurvePoint { temp_c: 88, duty_percent: shift(92) },
        ]
    }

    pub fn validate(&self) -> Result<(), ValidationError> {
        if self.fixed_duty_percent > 100 {
            return Err(ValidationError::FanDutyOutOfRange(self.fixed_duty_percent));
        }
        if let Some(rpm) = self.max_rpm {
            if !(1800..=5800).contains(&rpm) {
                return Err(ValidationError::FanRpmOutOfRange(rpm));
            }
        }
        if let Some(rpm) = self.fixed_rpm {
            if !(1800..=5800).contains(&rpm) {
                return Err(ValidationError::FanRpmOutOfRange(rpm));
            }
        }
        Self::validate_curve(&self.cpu_curve)?;
        Self::validate_curve(&self.gpu_curve)?;
        Ok(())
    }

    pub fn validate_curve(points: &[FanCurvePoint]) -> Result<(), ValidationError> {
        if !(3..=8).contains(&points.len()) {
            return Err(ValidationError::InvalidFanCurveLength(points.len()));
        }
        let mut prev_temp: Option<u8> = None;
        for p in points {
            if !(30..=95).contains(&p.temp_c) {
                return Err(ValidationError::FanTempOutOfRange(p.temp_c));
            }
            if p.duty_percent > 100 {
                return Err(ValidationError::FanDutyOutOfRange(p.duty_percent));
            }
            if let Some(prev) = prev_temp {
                if p.temp_c <= prev {
                    return Err(ValidationError::FanTempNotMonotonic);
                }
            }
            prev_temp = Some(p.temp_c);
        }
        Ok(())
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum CpuBoostPolicy {
    Disabled,
    Efficient,
    Aggressive,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct CpuTuningPlan {
    pub spl_watts: u16,
    pub sppt_watts: u16,
    pub temp_limit_c: u8,
    pub boost_policy: CpuBoostPolicy,
    pub pbo_scalar: u8,
    pub all_core_curve: i16,
    pub per_core_curve: [i16; 8],
}

impl CpuTuningPlan {
    pub fn validate(&self) -> Result<(), ValidationError> {
        if !(15..=160).contains(&self.spl_watts) {
            return Err(ValidationError::CpuPowerOutOfRange(self.spl_watts, 15, 160));
        }
        if !(15..=180).contains(&self.sppt_watts) {
            return Err(ValidationError::CpuPowerOutOfRange(self.sppt_watts, 15, 180));
        }
        if !(65..=100).contains(&self.temp_limit_c) {
            return Err(ValidationError::CpuTempLimitOutOfRange(self.temp_limit_c));
        }
        if !(1..=10).contains(&self.pbo_scalar) {
            return Err(ValidationError::PboScalarOutOfRange(self.pbo_scalar));
        }
        if !(-50..=0).contains(&self.all_core_curve) {
            return Err(ValidationError::CurveOptimizerOutOfRange(self.all_core_curve));
        }
        for v in self.per_core_curve {
            if !(-50..=0).contains(&v) {
                return Err(ValidationError::CurveOptimizerOutOfRange(v));
            }
        }
        Ok(())
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum MuxMode {
    Hybrid,
    Discrete,
    Integrated,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct GpuTuningPlan {
    pub mux_mode: MuxMode,
    pub core_offset_mhz: i16,
    pub mem_offset_mhz: i16,
    pub power_limit_w: u16,
    pub core_clock_cap_mhz: Option<u32>,
}

impl GpuTuningPlan {
    pub fn validate(&self) -> Result<(), ValidationError> {
        if !(45..=175).contains(&self.power_limit_w) {
            return Err(ValidationError::GpuPowerOutOfRange(self.power_limit_w));
        }
        Ok(())
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum KeyboardEffect {
    Static,
    Breathing,
    Wave,
    Off,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct KeyboardLightingPlan {
    pub effect: KeyboardEffect,
    pub color_hex: String,
    pub brightness_percent: u8,
    pub lid_logo_enabled: bool,
    pub follow_mode_accent: bool,
}

impl KeyboardLightingPlan {
    pub fn validate(&self) -> Result<(), ValidationError> {
        if self.brightness_percent > 100 {
            return Err(ValidationError::BrightnessOutOfRange(self.brightness_percent));
        }
        Ok(())
    }
}

/// All 13 quick-control toggles matching the XISURA quick console.
#[derive(Debug, Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Hash, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum QuickSettingKey {
    Wifi,
    Bluetooth,
    FnLock,
    WinKeyLock,
    Touchpad,
    LidLogo,
    StrongCooling,
    MicMute,
    KeepAwake,
    OsdEnabled,
    HighRefresh,
    AutoSchedule,
    KeyboardBacklight,
}

#[derive(Debug, Clone, Default, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct QuickSettingsState {
    pub values: BTreeMap<QuickSettingKey, bool>,
}

impl QuickSettingsState {
    pub fn default_state() -> Self {
        let mut values = BTreeMap::new();
        values.insert(QuickSettingKey::Wifi, true);
        values.insert(QuickSettingKey::Bluetooth, true);
        values.insert(QuickSettingKey::FnLock, false);
        values.insert(QuickSettingKey::WinKeyLock, false);
        values.insert(QuickSettingKey::Touchpad, true);
        values.insert(QuickSettingKey::LidLogo, true);
        values.insert(QuickSettingKey::StrongCooling, false);
        values.insert(QuickSettingKey::MicMute, false);
        values.insert(QuickSettingKey::KeepAwake, false);
        values.insert(QuickSettingKey::OsdEnabled, true);
        values.insert(QuickSettingKey::HighRefresh, true);
        values.insert(QuickSettingKey::AutoSchedule, false);
        values.insert(QuickSettingKey::KeyboardBacklight, true);
        Self { values }
    }

    pub fn is_enabled(&self, key: QuickSettingKey) -> bool {
        self.values.get(&key).copied().unwrap_or(false)
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn fan_curve_validation_rejects_non_monotonic_and_out_of_range() {
        let ok = FanPlan::recommended_curve(0);
        assert!(FanPlan::validate_curve(&ok).is_ok());

        let too_short = &ok[..2];
        assert_eq!(FanPlan::validate_curve(too_short), Err(ValidationError::InvalidFanCurveLength(2)));

        let mut bad_order = ok.clone();
        bad_order[2].temp_c = bad_order[1].temp_c;
        assert_eq!(FanPlan::validate_curve(&bad_order), Err(ValidationError::FanTempNotMonotonic));

        let mut bad_duty = ok;
        bad_duty[4].duty_percent = 120;
        assert_eq!(FanPlan::validate_curve(&bad_duty), Err(ValidationError::FanDutyOutOfRange(120)));
    }
}
