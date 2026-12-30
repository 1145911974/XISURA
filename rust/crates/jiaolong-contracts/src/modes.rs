use serde::{Deserialize, Serialize};

/// Hardware performance mode matching C# `Jiaolong.Contracts.Models.PerformanceMode`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum PerformanceMode {
    Quiet,
    Balanced,
    Turbo,
    Custom,
}

/// Logical mode shown in UI & presets, matching C# `ControlModeId`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Hash, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum ControlModeId {
    Office,
    Gaming,
    Turbo,
    Custom1,
    Custom2,
    Custom3,
}

impl ControlModeId {
    pub const ALL: [Self; 6] = [
        Self::Office,
        Self::Gaming,
        Self::Turbo,
        Self::Custom1,
        Self::Custom2,
        Self::Custom3,
    ];

    pub fn default_hardware_mode(self) -> PerformanceMode {
        match self {
            Self::Office | Self::Custom1 => PerformanceMode::Quiet,
            Self::Gaming | Self::Custom2 => PerformanceMode::Balanced,
            Self::Turbo | Self::Custom3 => PerformanceMode::Turbo,
        }
    }

    /// Maps logical modes onto preset slots (`Custom1 -> 1`, `Custom2 -> 2`, `Custom3 -> 3`).
    pub fn default_slot(self) -> u8 {
        match self {
            Self::Custom1 => 1,
            Self::Custom3 => 3,
            _ => 2,
        }
    }

    pub fn display_name(self) -> &'static str {
        match self {
            Self::Office => "办公",
            Self::Gaming => "游戏",
            Self::Turbo => "狂飙",
            Self::Custom1 => "自定义 1",
            Self::Custom2 => "自定义 2",
            Self::Custom3 => "自定义 3",
        }
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum TurboBranchTier {
    Quiet,
    Standard,
    Extreme,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum ControlPageId {
    Home,
    Performance,
    Gpu,
    Fan,
    Lighting,
    Automation,
    Settings,
}

impl ControlPageId {
    pub const ALL: [Self; 7] = [
        Self::Home,
        Self::Performance,
        Self::Gpu,
        Self::Fan,
        Self::Lighting,
        Self::Automation,
        Self::Settings,
    ];
}

/// Decoupled background asset descriptor.
/// Currently points to static `ModeScenes/<folder>/plate-16x10.png` plates so future
/// procedural or shader backgrounds can replace all static assets cleanly in one place.
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct BackgroundAssetDescriptor {
    pub scene_id: String,
    pub display_name: String,
    pub mode: ControlModeId,
    pub variant: u8,
    pub accent_hex: String,
    pub kind: BackgroundAssetKind,
    pub asset_path: String,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub enum BackgroundAssetKind {
    StaticPlate,
    /// Reserved for future full replacement once custom procedural scenes are crafted.
    ProceduralReserved,
}

pub struct StaticBackgroundCatalog;

impl StaticBackgroundCatalog {
    pub fn all() -> Vec<BackgroundAssetDescriptor> {
        vec![
            Self::entry("office_orbital_focus", "星轨聚焦", ControlModeId::Office, 0, "#38a8ff"),
            Self::entry("office_constellation_flow", "星图流线", ControlModeId::Office, 1, "#4ca8ff"),
            Self::entry("game_volumetric_cloud", "炽焰星云", ControlModeId::Gaming, 0, "#ff7a18"),
            Self::entry("game_facet_arena", "琥珀晶面", ControlModeId::Gaming, 1, "#ffaa2b"),
            Self::entry("turbo_digital_fault_planes", "红光断层", ControlModeId::Turbo, 0, "#ff1e32"),
            Self::entry("turbo_hex_pressure_cells", "猩红蜂巢", ControlModeId::Turbo, 1, "#ff1a2e"),
            Self::entry("custom_preset_1_graphite_strata", "石墨层岩", ControlModeId::Custom1, 0, "#cbd5e1"),
            Self::entry("custom_preset_2_liquid_jade", "液态翡翠", ControlModeId::Custom2, 0, "#2ee89a"),
            Self::entry("custom_preset_3_purple_filaments", "极光紫丝", ControlModeId::Custom3, 0, "#b666ff"),
        ]
    }

    pub fn for_mode(mode: ControlModeId, variant: u8) -> BackgroundAssetDescriptor {
        let all = Self::all();
        all.iter()
            .find(|item| item.mode == mode && item.variant == variant)
            .or_else(|| all.iter().find(|item| item.mode == mode))
            .cloned()
            .expect("static background catalog always contains every mode")
    }

    fn entry(
        scene_id: &str,
        display_name: &str,
        mode: ControlModeId,
        variant: u8,
        accent_hex: &str,
    ) -> BackgroundAssetDescriptor {
        BackgroundAssetDescriptor {
            scene_id: scene_id.to_owned(),
            display_name: display_name.to_owned(),
            mode,
            variant,
            accent_hex: accent_hex.to_owned(),
            kind: BackgroundAssetKind::StaticPlate,
            asset_path: format!("ModeScenes/{scene_id}/plate-16x10.png"),
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn control_mode_maps_to_expected_hardware_mode_and_slot() {
        assert_eq!(ControlModeId::Office.default_hardware_mode(), PerformanceMode::Quiet);
        assert_eq!(ControlModeId::Gaming.default_hardware_mode(), PerformanceMode::Balanced);
        assert_eq!(ControlModeId::Turbo.default_hardware_mode(), PerformanceMode::Turbo);
        assert_eq!(ControlModeId::Custom1.default_hardware_mode(), PerformanceMode::Quiet);
        assert_eq!(ControlModeId::Custom2.default_hardware_mode(), PerformanceMode::Balanced);
        assert_eq!(ControlModeId::Custom3.default_hardware_mode(), PerformanceMode::Turbo);
        assert_eq!(ControlModeId::Custom1.default_slot(), 1);
        assert_eq!(ControlModeId::Custom2.default_slot(), 2);
        assert_eq!(ControlModeId::Custom3.default_slot(), 3);
    }

    #[test]
    fn static_background_catalog_covers_all_9_plates() {
        let all = StaticBackgroundCatalog::all();
        assert_eq!(all.len(), 9);
        assert!(all.iter().all(|b| b.kind == BackgroundAssetKind::StaticPlate));
        assert_eq!(
            StaticBackgroundCatalog::for_mode(ControlModeId::Custom2, 0).asset_path,
            "ModeScenes/custom_preset_2_liquid_jade/plate-16x10.png"
        );
        // Variant overflow safely falls back to the mode's primary static plate.
        assert_eq!(
            StaticBackgroundCatalog::for_mode(ControlModeId::Turbo, 9).scene_id,
            "turbo_digital_fault_planes"
        );
    }
}
