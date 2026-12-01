using System.Text.Json;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Prototype.Controls;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class FanPresetIntentTests
{
    [TestMethod]
    public void Strategy_and_layout_changes_save_the_selected_targets_without_numeric_edits()
    {
        var initial = DefaultControlPresets.Create(ControlPageId.Fan, PresetKey.Create(ControlModeId.Gaming, 1));
        var draft = initial.Payload.Deserialize<FanCurveState>()!;
        foreach (var target in new[]
        {
            draft with { Strategy = "Fixed" },
            draft with { Strategy = "Curve" },
            draft with { Strategy = "Curve", IsShared = true }
        })
        {
            var saved = Merge(initial, target);
            AssertSet(saved, "strategy", JsonSerializer.SerializeToElement(target.Strategy));
            if (target.Strategy == "Fixed")
                AssertSet(saved, "fixedRpm", JsonSerializer.SerializeToElement(target.FixedRpm));
            else
            {
                AssertSet(saved, "isShared", JsonSerializer.SerializeToElement(target.IsShared));
                foreach (string field in target.IsShared ? new[] { "shared" } : new[] { "cpu", "gpu" })
                    AssertSet(saved, field, Property(saved.Payload, field));
                var switched = Merge(saved, target with { IsShared = !target.IsShared });
                AssertSet(switched, "isShared", JsonSerializer.SerializeToElement(!target.IsShared));
                foreach (string field in target.IsShared ? new[] { "cpu", "gpu" } : new[] { "shared" })
                    AssertSet(switched, field, Property(switched.Payload, field));
                foreach (string field in target.IsShared ? new[] { "shared" } : new[] { "cpu", "gpu" })
                    Assert.AreEqual(SettingIntent.Keep, switched.Settings[field].Intent, field);
            }
            Assert.AreEqual(SettingIntent.Keep, saved.Settings["maximumRpm"].Intent);
            Assert.AreEqual(SettingIntent.Keep, saved.Settings["strongCooling"].Intent);
            Assert.IsTrue(PresetValidation.Validate(saved).IsValid);
        }
        var unchanged = Merge(initial, draft);
        Assert.AreEqual(SettingIntent.Keep, unchanged.Settings["fixedRpm"].Intent);
        Assert.AreEqual(SettingIntent.Keep, unchanged.Settings["cpu"].Intent);
        Assert.AreEqual(SettingIntent.Keep, unchanged.Settings["gpu"].Intent);
    }

    [TestMethod]
    public void Partial_legacy_payload_does_not_require_unrelated_layout_or_strategy_fields()
    {
        var initial = DefaultControlPresets.Create(ControlPageId.Fan, PresetKey.Create(ControlModeId.Gaming, 1));
        var legacy = initial with { SchemaVersion = 1, Payload = JsonSerializer.SerializeToElement(new { fixedRpm = 3000 }) };
        var fixedPreset = PresetCatalogController.MergeDraft(legacy, legacy.DisplayName,
            JsonSerializer.SerializeToElement(new { strategy = "Fixed" }));
        AssertSet(fixedPreset, "fixedRpm", JsonSerializer.SerializeToElement(3000));
        var layoutOnly = PresetCatalogController.MergeDraft(legacy, legacy.DisplayName,
            JsonSerializer.SerializeToElement(new { isShared = true }));
        AssertSet(layoutOnly, "isShared", JsonSerializer.SerializeToElement(true));
        Assert.IsFalse(layoutOnly.Settings.TryGetValue("fixedRpm", out var rpm) && rpm.Intent != SettingIntent.Keep);
    }

    private static PagePresetEnvelope Merge(PagePresetEnvelope previous, FanCurveState draft) =>
        PresetCatalogController.MergeDraft(previous, previous.DisplayName, JsonSerializer.SerializeToElement(draft));

    private static JsonElement Property(JsonElement payload, string field) => payload.EnumerateObject()
        .Single(property => property.Name.Equals(field, StringComparison.OrdinalIgnoreCase)).Value;

    private static void AssertSet(PagePresetEnvelope preset, string field, JsonElement expected)
    {
        Assert.AreEqual(SettingIntent.Set, preset.Settings[field].Intent, field);
        Assert.IsTrue(JsonElement.DeepEquals(expected, preset.Settings[field].Value!.Value), field);
    }
}
