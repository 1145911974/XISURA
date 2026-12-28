using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Protocol;

namespace Jiaolong.Contracts.Tests;

[TestClass]
public sealed class SmuSubmissionContractTests
{
    [TestMethod]
    public void Submission_round_trips_all_fields_through_polymorphic_ipc()
    {
        foreach (var field in Enum.GetValues<CpuSmuLimitField>())
        {
            HardwareCommand command = new SubmitCpuSmuLimitCommand(Guid.NewGuid(), field,
                field == CpuSmuLimitField.RsmuTemperatureC ? 80 : 60_000, true)
            {
                ClientSessionId = Guid.NewGuid()
            };
            var json = JsonSerializer.Serialize(command, ProtocolJsonContext.Default.HardwareCommand);
            StringAssert.Contains(json, "submitCpuSmuLimit");
            var restored = JsonSerializer.Deserialize(json, ProtocolJsonContext.Default.HardwareCommand);
            Assert.AreEqual(command, restored);
        }
    }

    [TestMethod]
    public void Submission_enforces_field_ranges_and_risk_confirmation()
    {
        var operation = Guid.NewGuid();
        foreach (var (field, minimum, maximum) in new[]
        {
            (CpuSmuLimitField.StapmMilliwatts, 45_000, 120_000),
            (CpuSmuLimitField.FastPptMilliwatts, 45_000, 120_000),
            (CpuSmuLimitField.SlowPptMilliwatts, 45_000, 120_000),
            (CpuSmuLimitField.VrmMilliamps, 1_000, 200_000),
            (CpuSmuLimitField.RsmuTemperatureC, 40, 100)
        })
        {
            Assert.IsNull(CommandValidation.Validate(new SubmitCpuSmuLimitCommand(operation, field, minimum, true)));
            Assert.IsNull(CommandValidation.Validate(new SubmitCpuSmuLimitCommand(operation, field, maximum, true)));
            foreach (var command in new[]
            {
                new SubmitCpuSmuLimitCommand(operation, field, minimum - 1, true),
                new SubmitCpuSmuLimitCommand(operation, field, maximum + 1, true),
                new SubmitCpuSmuLimitCommand(operation, field, minimum, false)
            })
            {
                var error = CommandValidation.Validate(command);
                Assert.IsNotNull(error);
                Assert.AreEqual(ErrorCode.ValidationFailed, error.Code);
                Assert.AreEqual(operation, error.CorrelationId);
            }
        }
        Assert.IsNotNull(CommandValidation.Validate(new SubmitCpuSmuLimitCommand(operation, (CpuSmuLimitField)999, 60_000, true)));
    }
}
