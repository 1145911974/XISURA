using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Contracts.Protocol;

namespace Jiaolong.Contracts.Tests;

[TestClass]
public sealed class CpuPresetFollowContractTests
{
    [TestMethod]
    public void Authorization_requires_confirmation_valid_identity_and_unique_bounded_bindings()
    {
        var reference = new PresetSubmissionReference(new PresetKey(ControlModeId.Office, 1), 1, CpuUnverifiedSubmissionField.OemSplWatts, 60);
        var command = new AuthorizeCpuPresetFollowCommand(Guid.NewGuid(), 3, [reference], true);
        Assert.IsNull(CommandValidation.Validate(command));
        Assert.IsNull(CommandValidation.Validate(command with { ConfigurationRevision = 0 }));
        foreach (var invalid in new[]
        {
            command with { RiskConfirmed = false },
            command with { ConfigurationRevision = -1 },
            command with { Bindings = null! },
            command with { Bindings = [] },
            command with { Bindings = [null!] },
            command with { Bindings = [reference, reference with { Revision = 2 }] },
            command with { Bindings = [reference with { Revision = 0 }] },
            command with { Bindings = [reference with { Key = new PresetKey((ControlModeId)999, 1) }] },
            command with { Bindings = [reference with { Key = new PresetKey(ControlModeId.Office, 0) }] },
            command with { Bindings = [reference with { Key = new PresetKey(ControlModeId.Office, 4) }] },
            command with { Bindings = [reference with { Field = (CpuUnverifiedSubmissionField)999 }] }
        })
        {
            var error = CommandValidation.Validate(invalid);
            Assert.IsNotNull(error);
        }
        var bindings = PresetKey.All.SelectMany(key => new[] { reference with { Key = key }, reference with { Key = key, Field = CpuUnverifiedSubmissionField.OemSpptWatts } }).Take(25).ToArray();
        Assert.IsNull(CommandValidation.Validate(command with { Bindings = bindings.Take(24).ToArray() }));
        Assert.IsNotNull(CommandValidation.Validate(command with { Bindings = bindings }));
    }

    [TestMethod]
    public void Authorization_enforces_each_fields_units_and_boundaries()
    {
        foreach (var field in Enum.GetValues<CpuUnverifiedSubmissionField>())
        {
            var (minimum, maximum) = field switch
            {
                CpuUnverifiedSubmissionField.OemTemperatureLimitC or CpuUnverifiedSubmissionField.SmuRsmuTemperatureC => (40, 100),
                CpuUnverifiedSubmissionField.OemSplWatts or CpuUnverifiedSubmissionField.OemSpptWatts => (45, 75),
                CpuUnverifiedSubmissionField.SmuVrmMilliamps => (1_000, 200_000),
                _ => (45_000, 120_000)
            };
            foreach (var value in new[] { minimum - 1, minimum, maximum, maximum + 1 })
            {
                var command = new AuthorizeCpuPresetFollowCommand(Guid.NewGuid(), 3, [new(new PresetKey(ControlModeId.Office, 1), 1, field, value)], true);
                Assert.AreEqual(value < minimum || value > maximum, CommandValidation.Validate(command) is not null, $"{field}: {value}");
            }
        }
    }

    [TestMethod]
    public void Authorization_round_trips_session_and_preserves_invalid_null_bindings()
    {
        var command = new AuthorizeCpuPresetFollowCommand(Guid.NewGuid(), 3, [new(new PresetKey(ControlModeId.Gaming, 2), 9, CpuUnverifiedSubmissionField.SmuStapmMilliwatts, 60_000)], true)
        { ClientSessionId = Guid.NewGuid() };
        var json = JsonSerializer.Serialize(command, ProtocolJsonContext.Default.HardwareCommand);
        var restored = JsonSerializer.Deserialize(json, ProtocolJsonContext.Default.HardwareCommand) as AuthorizeCpuPresetFollowCommand;
        Assert.IsNotNull(restored);
        Assert.AreEqual(command.OperationId, restored.OperationId);
        Assert.AreEqual(command.ConfigurationRevision, restored.ConfigurationRevision);
        Assert.AreEqual(command.ClientSessionId, restored.ClientSessionId);
        CollectionAssert.AreEqual(command.Bindings, restored.Bindings);
        Assert.IsTrue(restored.RiskConfirmed);
        foreach (var invalidJson in new[]
        {
            "{\"type\":\"authorizeCpuPresetFollow\",\"riskConfirmed\":true}",
            "{\"type\":\"authorizeCpuPresetFollow\",\"riskConfirmed\":true,\"bindings\":null}",
            "{\"type\":\"authorizeCpuPresetFollow\",\"riskConfirmed\":true,\"bindings\":[null]}"
        })
            Assert.IsNotNull(CommandValidation.Validate(JsonSerializer.Deserialize(invalidJson, ProtocolJsonContext.Default.HardwareCommand)!));
    }
}
