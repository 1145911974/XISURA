using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Protocol;

namespace Jiaolong.Contracts.Tests;

[TestClass]
public sealed class OemSubmissionContractTests
{
    [TestMethod]
    public void Submission_command_has_explicit_fields_and_survives_polymorphic_ipc()
    {
        var assembly = typeof(HardwareCommand).Assembly;
        var fieldType = assembly.GetType("Jiaolong.Contracts.Commands.CpuOemLimitField");
        var commandType = assembly.GetType("Jiaolong.Contracts.Commands.SubmitCpuOemLimitCommand");
        Assert.IsNotNull(fieldType, "OEM submission enum missing.");
        Assert.IsNotNull(commandType, "OEM submission command missing.");
        var field = Enum.Parse(fieldType, "SplWatts");
        var operation = Guid.NewGuid();
        var session = Guid.NewGuid();
        var command = (HardwareCommand)Activator.CreateInstance(commandType, operation, field, 55, true)!;
        commandType.GetProperty("ClientSessionId")!.SetValue(command, session);
        Assert.IsNull(CommandValidation.Validate(command));
        var json = JsonSerializer.Serialize(command, ProtocolJsonContext.Default.HardwareCommand);
        var restored = JsonSerializer.Deserialize(json, ProtocolJsonContext.Default.HardwareCommand)!;
        Assert.AreEqual(commandType, restored.GetType());
        Assert.AreEqual(operation, restored.OperationId);
        Assert.AreEqual(session, restored.ClientSessionId);
        Assert.AreEqual(55, commandType.GetProperty("Value")!.GetValue(restored));
        Assert.IsNotNull(typeof(CommandResult).GetProperty("SubmissionStatus"));
        Assert.IsNotNull(typeof(CommandResult).GetProperty("RestorationStatus"));
    }

    [TestMethod]
    public void Submission_requires_known_field_confirmed_risk_and_exact_range()
    {
        var id = Guid.NewGuid();
        foreach (var field in new[] { CpuOemLimitField.SplWatts, CpuOemLimitField.SpptWatts })
        {
            Assert.IsNull(CommandValidation.Validate(new SubmitCpuOemLimitCommand(id, field, 45, true)));
            Assert.IsNull(CommandValidation.Validate(new SubmitCpuOemLimitCommand(id, field, 75, true)));
            Assert.IsNotNull(CommandValidation.Validate(new SubmitCpuOemLimitCommand(id, field, 44, true)));
            Assert.IsNotNull(CommandValidation.Validate(new SubmitCpuOemLimitCommand(id, field, 76, true)));
        }
        Assert.IsNull(CommandValidation.Validate(new SubmitCpuOemLimitCommand(id, CpuOemLimitField.TemperatureLimitC, 40, true)));
        Assert.IsNull(CommandValidation.Validate(new SubmitCpuOemLimitCommand(id, CpuOemLimitField.TemperatureLimitC, 100, true)));
        Assert.IsNotNull(CommandValidation.Validate(new SubmitCpuOemLimitCommand(id, CpuOemLimitField.TemperatureLimitC, 101, true)));
        Assert.IsNotNull(CommandValidation.Validate(new SubmitCpuOemLimitCommand(id, (CpuOemLimitField)42, 55, true)));
        Assert.IsNotNull(CommandValidation.Validate(new SubmitCpuOemLimitCommand(id, CpuOemLimitField.SplWatts, 55, false)));
    }
}
