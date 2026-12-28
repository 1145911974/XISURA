using System.Text.Json;
using Jiaolong.Contracts.Models;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Protocol;

namespace Jiaolong.Contracts.Tests;

[TestClass]
public sealed class CpuUnverifiedPresetTests
{
    [TestMethod]
    public void Submissions_round_trip_without_becoming_setting_intents_and_legacy_json_remains_valid()
    {
        var legacy = Create() with { SchemaVersion = 1, Payload = JsonSerializer.SerializeToElement(new { temperatureLimitC = 80 }) };
        var json = JsonSerializer.Serialize(legacy, ProtocolJsonContext.Default.PagePresetEnvelope);
        Assert.IsFalse(json.Contains("cpuUnverifiedSubmissions", StringComparison.OrdinalIgnoreCase));
        Assert.IsNull(JsonSerializer.Deserialize(json, ProtocolJsonContext.Default.PagePresetEnvelope)!.CpuUnverifiedSubmissions);
        Assert.IsTrue(PresetValidation.Validate(legacy).IsValid);
        var preset = Create() with { CpuUnverifiedSubmissions = [new(CpuUnverifiedSubmissionField.OemSplWatts, 55)] };
        var restored = JsonSerializer.Deserialize(JsonSerializer.Serialize(preset, ProtocolJsonContext.Default.PagePresetEnvelope),
            ProtocolJsonContext.Default.PagePresetEnvelope)!;
        Assert.AreEqual(preset.CpuUnverifiedSubmissions[0], restored.CpuUnverifiedSubmissions![0]);
        Assert.AreEqual(0, restored.Settings.Count);
        Assert.IsTrue(PresetValidation.Validate(restored, requireWritable: true).IsValid);
    }

    [TestMethod]
    public void Submission_ranges_match_single_field_commands()
    {
        var allFields = new List<CpuUnverifiedSubmission>();
        foreach (var (field, minimum, maximum) in new[]
        {
            (CpuUnverifiedSubmissionField.OemTemperatureLimitC, 40, 100),
            (CpuUnverifiedSubmissionField.OemSplWatts, 45, 75),
            (CpuUnverifiedSubmissionField.OemSpptWatts, 45, 75),
            (CpuUnverifiedSubmissionField.SmuStapmMilliwatts, 45_000, 120_000),
            (CpuUnverifiedSubmissionField.SmuFastPptMilliwatts, 45_000, 120_000),
            (CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts, 45_000, 120_000),
            (CpuUnverifiedSubmissionField.SmuVrmMilliamps, 1_000, 200_000),
            (CpuUnverifiedSubmissionField.SmuRsmuTemperatureC, 40, 100)
        })
        {
            allFields.Add(new(field, minimum));
            foreach (var value in new[] { minimum - 1, minimum, maximum, maximum + 1 })
                Assert.AreEqual(value >= minimum && value <= maximum,
                    PresetValidation.Validate(Create() with { CpuUnverifiedSubmissions = [new(field, value)] }).IsValid,
                    $"{field}: {value}");
        }
        Assert.IsTrue(PresetValidation.Validate(Create() with { CpuUnverifiedSubmissions = allFields }).IsValid);
    }

    [TestMethod]
    public void Submissions_reject_duplicates_unknown_fields_null_entries_other_pages_and_excess_count()
    {
        var entry = new CpuUnverifiedSubmission(CpuUnverifiedSubmissionField.OemSplWatts, 55);
        foreach (var entries in new CpuUnverifiedSubmission[][]
        {
            [entry, entry], [new((CpuUnverifiedSubmissionField)999, 55)], [null!],
            Enumerable.Repeat(entry, 9).ToArray()
        })
            Assert.IsFalse(PresetValidation.Validate(Create() with { CpuUnverifiedSubmissions = entries }).IsValid);
        Assert.IsFalse(PresetValidation.Validate(Create() with
        {
            Page = ControlPageId.Gpu, Payload = JsonSerializer.SerializeToElement(new { coreOffsetKhz = 0 }),
            CpuUnverifiedSubmissions = [entry]
        }).IsValid);
    }

    [TestMethod]
    public void Submissions_require_schema_four_while_older_presets_without_them_remain_valid()
    {
        var current = Create();
        Assert.IsTrue(PresetValidation.Validate(current with { CpuUnverifiedSubmissions = [] }).IsValid);
        foreach (int version in new[] { 1, 2, 3 })
        {
            var legacy = current with { SchemaVersion = version };
            Assert.IsTrue(PresetValidation.Validate(legacy).IsValid, $"schema {version}");
            foreach (var submissions in new CpuUnverifiedSubmission[][]
            {
                [], [new(CpuUnverifiedSubmissionField.OemSplWatts, 55)]
            })
                Assert.IsFalse(PresetValidation.Validate(legacy with { CpuUnverifiedSubmissions = submissions }).IsValid,
                    $"schema {version}, submissions {submissions.Length}");
        }
    }

    private static PagePresetEnvelope Create() => new(PagePresetEnvelope.CurrentSchemaVersion, ControlPageId.Performance,
        PresetKey.Create(ControlModeId.Custom1, 1), "CPU", JsonSerializer.SerializeToElement(new
        {
            temperatureLimitC = 80, splWatts = 55, spptWatts = 65,
            acMaxFrequencyMhz = 4000, dcMaxFrequencyMhz = 3000, isBoostEnabled = true,
            windowsPowerSchemeId = Guid.Empty, acMinActiveCoresPercent = (int?)null,
            dcMinActiveCoresPercent = (int?)null, negativeCurveOptimizer = (int?)null,
            advancedCpuTuning = (AdvancedCpuTuningPlan?)null
        }),
        DateTimeOffset.UtcNow);
}
