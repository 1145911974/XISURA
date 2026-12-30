use crate::controls::{
    CpuBoostPolicy, CpuTuningPlan, FanControlMode, FanPlan, GpuTuningPlan, KeyboardEffect,
    KeyboardLightingPlan, MuxMode, ValidationError,
};
use crate::modes::{ControlModeId, PerformanceMode, TurboBranchTier};
use serde::{Deserialize, Serialize};
use std::collections::BTreeMap;

#[derive(Debug, Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Hash, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct PresetKey {
    pub mode: ControlModeId,
    pub slot: u8,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct ModePreset {
    pub key: PresetKey,
    pub name: String,
    pub hardware_mode: PerformanceMode,
    pub turbo_tier: Option<TurboBranchTier>,
    pub cpu: CpuTuningPlan,
    pub gpu: GpuTuningPlan,
    pub fan: FanPlan,
    pub lighting: KeyboardLightingPlan,
    pub prefer_high_refresh: bool,
}

impl ModePreset {
    pub fn validate(&self) -> Result<(), ValidationError> {
        self.cpu.validate()?;
        self.gpu.validate()?;
        self.fan.validate()?;
        self.lighting.validate()?;
        Ok(())
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct PresetCatalogState {
    pub revision: u64,
    pub presets: BTreeMap<String, ModePreset>,
}

impl PresetCatalogState {
    pub fn key_id(key: PresetKey) -> String {
        format!("{:?}:{}", key.mode, key.slot)
    }

    pub fn upsert(&mut self, preset: ModePreset) -> Result<(), ValidationError> {
        preset.validate()?;
        self.presets.insert(Self::key_id(preset.key), preset);
        self.revision += 1;
        Ok(())
    }

    pub fn get(&self, key: PresetKey) -> Option<&ModePreset> {
        self.presets.get(&Self::key_id(key))
    }

    /// Out-of-the-box ready presets for ALL 6 logical modes + Turbo Quiet/Extreme.
    /// Zero manual configuration required after installation.
    pub fn built_in_defaults() -> Self {
        let mut catalog = Self {
            revision: 0,
            presets: BTreeMap::new(),
        };
        let entries = [
            make_preset(ControlModeId::Office, 1, "极静续航", None, 35, 45, 78, CpuBoostPolicy::Disabled, 0, 50, MuxMode::Hybrid, -18, "#38a8ff", false),
            make_preset(ControlModeId::Office, 2, "办公静音", None, 45, 55, 82, CpuBoostPolicy::Disabled, 0, 55, MuxMode::Hybrid, -12, "#38a8ff", false),
            make_preset(ControlModeId::Office, 3, "轻快办公", None, 55, 65, 85, CpuBoostPolicy::Efficient, 0, 75, MuxMode::Hybrid, -6, "#38a8ff", true),
            make_preset(ControlModeId::Gaming, 1, "低温游戏", None, 70, 90, 88, CpuBoostPolicy::Efficient, -8, 105, MuxMode::Hybrid, -4, "#ff7a18", true),
            make_preset(ControlModeId::Gaming, 2, "游戏均衡", None, 85, 105, 92, CpuBoostPolicy::Efficient, -10, 120, MuxMode::Hybrid, 0, "#ff7a18", true),
            make_preset(ControlModeId::Gaming, 3, "满血游戏", None, 100, 120, 94, CpuBoostPolicy::Aggressive, -12, 135, MuxMode::Hybrid, 6, "#ff7a18", true),
            make_preset(ControlModeId::Turbo, 1, "静音狂飙", Some(TurboBranchTier::Quiet), 95, 115, 94, CpuBoostPolicy::Efficient, -12, 130, MuxMode::Hybrid, -4, "#ff3b4a", true),
            make_preset(ControlModeId::Turbo, 2, "默认狂飙", Some(TurboBranchTier::Standard), 108, 128, 95, CpuBoostPolicy::Aggressive, -13, 140, MuxMode::Hybrid, 4, "#ff2438", true),
            make_preset(ControlModeId::Turbo, 3, "极限狂飙", Some(TurboBranchTier::Extreme), 120, 140, 96, CpuBoostPolicy::Aggressive, -15, 150, MuxMode::Discrete, 12, "#ff1a2e", true),
            make_preset(ControlModeId::Custom1, 1, "静音创作者", None, 55, 70, 86, CpuBoostPolicy::Efficient, -8, 75, MuxMode::Hybrid, -8, "#cbd5e1", false),
            make_preset(ControlModeId::Custom1, 2, "影像剪辑", None, 75, 95, 90, CpuBoostPolicy::Efficient, -10, 105, MuxMode::Hybrid, -2, "#cbd5e1", true),
            make_preset(ControlModeId::Custom1, 3, "低温长续航", None, 42, 52, 80, CpuBoostPolicy::Disabled, -4, 55, MuxMode::Hybrid, -14, "#cbd5e1", false),
            make_preset(ControlModeId::Custom2, 1, "轻载均衡", None, 70, 90, 88, CpuBoostPolicy::Efficient, -10, 100, MuxMode::Hybrid, -4, "#2ee89a", true),
            make_preset(ControlModeId::Custom2, 2, "平衡高能", None, 90, 110, 92, CpuBoostPolicy::Efficient, -12, 125, MuxMode::Hybrid, 0, "#2ee89a", true),
            make_preset(ControlModeId::Custom2, 3, "渲染加速", None, 105, 125, 94, CpuBoostPolicy::Aggressive, -14, 140, MuxMode::Hybrid, 6, "#2ee89a", true),
            make_preset(ControlModeId::Custom3, 1, "电竞低延迟", None, 95, 115, 93, CpuBoostPolicy::Aggressive, -12, 130, MuxMode::Hybrid, 2, "#b666ff", true),
            make_preset(ControlModeId::Custom3, 2, "强效散热", None, 108, 128, 92, CpuBoostPolicy::Aggressive, -14, 140, MuxMode::Hybrid, 8, "#b666ff", true),
            make_preset(ControlModeId::Custom3, 3, "极客释放", None, 115, 135, 95, CpuBoostPolicy::Aggressive, -15, 145, MuxMode::Discrete, 8, "#b666ff", true),
        ];
        for p in entries {
            catalog.upsert(p).expect("built-in presets are always valid");
        }
        catalog
    }
}

#[allow(clippy::too_many_arguments)]
fn make_preset(
    mode: ControlModeId,
    slot: u8,
    name: &str,
    turbo_tier: Option<TurboBranchTier>,
    spl: u16,
    sppt: u16,
    temp_limit: u8,
    boost: CpuBoostPolicy,
    all_core_co: i16,
    gpu_power: u16,
    mux: MuxMode,
    fan_bias: i8,
    color_hex: &str,
    prefer_high_refresh: bool,
) -> ModePreset {
    ModePreset {
        key: PresetKey { mode, slot },
        name: name.to_owned(),
        hardware_mode: mode.default_hardware_mode(),
        turbo_tier,
        cpu: CpuTuningPlan {
            spl_watts: spl,
            sppt_watts: sppt,
            temp_limit_c: temp_limit,
            boost_policy: boost,
            pbo_scalar: 1,
            all_core_curve: all_core_co,
            per_core_curve: [all_core_co; 8],
        },
        gpu: GpuTuningPlan {
            mux_mode: mux,
            core_offset_mhz: 0,
            mem_offset_mhz: 0,
            power_limit_w: gpu_power,
            core_clock_cap_mhz: None,
        },
        fan: FanPlan {
            mode: if turbo_tier == Some(TurboBranchTier::Extreme) {
                FanControlMode::Curve
            } else {
                FanControlMode::Auto
            },
            fixed_duty_percent: 60,
            max_rpm: None,
            fixed_rpm: None,
            cpu_curve: FanPlan::recommended_curve(fan_bias),
            gpu_curve: FanPlan::recommended_curve(fan_bias),
        },
        lighting: KeyboardLightingPlan {
            effect: KeyboardEffect::Static,
            color_hex: color_hex.to_owned(),
            brightness_percent: 80,
            lid_logo_enabled: true,
            follow_mode_accent: true,
        },
        prefer_high_refresh,
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn built_in_catalog_seeds_every_logical_mode_ready_to_use() {
        let cat = PresetCatalogState::built_in_defaults();
        assert_eq!(cat.presets.len(), 18);
        for mode in ControlModeId::ALL {
            for slot in 1..=3 {
                let key = PresetKey { mode, slot };
                let preset = cat.get(key).expect("every logical mode has 3 default presets");
                assert!(preset.validate().is_ok());
            }
        }
        assert!(cat.get(PresetKey { mode: ControlModeId::Turbo, slot: 1 }).is_some());
        assert!(cat.get(PresetKey { mode: ControlModeId::Turbo, slot: 3 }).is_some());
    }
}
