using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Contracts.Protocol;

namespace Jiaolong.Contracts.Tests;

[TestClass]
public sealed class PresetSubmissionReferenceTests
{
    [TestMethod]
    public void Bound_submissions_require_exact_field_unit_value_and_valid_identity()
    {
        foreach (var (command, reference) in Cases())
        {
            Assert.IsNull(CommandValidation.Validate(command));
            Assert.IsNull(CommandValidation.Validate(Bind(command, reference)));
            foreach (var field in Enum.GetValues<CpuUnverifiedSubmissionField>().Append((CpuUnverifiedSubmissionField)999))
            {
                if (field != reference.Field)
                    Assert.IsNotNull(CommandValidation.Validate(Bind(command, reference with { Field = field })));
            }
            foreach (var invalid in new[]
            {
                reference with { Revision = 0 },
                reference with { Revision = -1 },
                reference with { Value = reference.Value + 1 },
                reference with { Value = reference.Value * 1000 },
                reference with { Key = new PresetKey((ControlModeId)999, 1) },
                reference with { Key = new PresetKey(ControlModeId.Office, 0) },
                reference with { Key = new PresetKey(ControlModeId.Office, 4) }
            })
                Assert.IsNotNull(CommandValidation.Validate(Bind(command, invalid)));
        }
    }

    [TestMethod]
    public void Bound_and_manual_submissions_round_trip_through_generated_ipc_context()
    {
        foreach (var (command, reference) in Cases())
        {
            foreach (var original in new[] { command, Bind(command, reference) })
            {
                var json = JsonSerializer.Serialize(original, ProtocolJsonContext.Default.HardwareCommand);
                var restored = JsonSerializer.Deserialize(json, ProtocolJsonContext.Default.HardwareCommand);
                Assert.AreEqual(original, restored);
                Assert.IsNull(CommandValidation.Validate(restored!));
            }
            var legacyJson = JsonSerializer.SerializeToNode(command, ProtocolJsonContext.Default.HardwareCommand)!;
            legacyJson.AsObject().Remove("presetSubmission");
            Assert.AreEqual(command, JsonSerializer.Deserialize(legacyJson.ToJsonString(), ProtocolJsonContext.Default.HardwareCommand));
        }
    }

    private static HardwareCommand Bind(HardwareCommand command, PresetSubmissionReference reference) => command switch
    {
        SubmitCpuOemLimitCommand oem => oem with { PresetSubmission = reference },
        SubmitCpuSmuLimitCommand smu => smu with { PresetSubmission = reference },
        _ => throw new ArgumentOutOfRangeException(nameof(command))
    };

    private static IEnumerable<(HardwareCommand Command, PresetSubmissionReference Reference)> Cases()
    {
        foreach (var (field, presetField, value) in new[]
        {
            (CpuOemLimitField.TemperatureLimitC, CpuUnverifiedSubmissionField.OemTemperatureLimitC, 80),
            (CpuOemLimitField.SplWatts, CpuUnverifiedSubmissionField.OemSplWatts, 60),
            (CpuOemLimitField.SpptWatts, CpuUnverifiedSubmissionField.OemSpptWatts, 60)
        })
            yield return (new SubmitCpuOemLimitCommand(Guid.NewGuid(), field, value, true), Reference(presetField, value));
        foreach (var (field, presetField, value) in new[]
        {
            (CpuSmuLimitField.StapmMilliwatts, CpuUnverifiedSubmissionField.SmuStapmMilliwatts, 60_000),
            (CpuSmuLimitField.FastPptMilliwatts, CpuUnverifiedSubmissionField.SmuFastPptMilliwatts, 60_000),
            (CpuSmuLimitField.SlowPptMilliwatts, CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts, 60_000),
            (CpuSmuLimitField.VrmMilliamps, CpuUnverifiedSubmissionField.SmuVrmMilliamps, 60_000),
            (CpuSmuLimitField.RsmuTemperatureC, CpuUnverifiedSubmissionField.SmuRsmuTemperatureC, 80)
        })
            yield return (new SubmitCpuSmuLimitCommand(Guid.NewGuid(), field, value, true), Reference(presetField, value));
    }

    private static PresetSubmissionReference Reference(CpuUnverifiedSubmissionField field, int value) =>
        new(new PresetKey(ControlModeId.Office, 1), 7, field, value);
}
