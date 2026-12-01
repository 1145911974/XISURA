using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class CpuPresetUnverifiedExecutorTests
{
    [TestMethod]
    public void Shared_factory_preserves_each_field_value_binding_operation_and_risk_decision()
    {
        var key = PresetKey.Create(ControlModeId.Office, 1);
        var cases = new (CpuUnverifiedSubmissionField Field, object Target, int Value)[]
        {
            (CpuUnverifiedSubmissionField.OemTemperatureLimitC, CpuOemLimitField.TemperatureLimitC, 85),
            (CpuUnverifiedSubmissionField.OemSplWatts, CpuOemLimitField.SplWatts, 55),
            (CpuUnverifiedSubmissionField.OemSpptWatts, CpuOemLimitField.SpptWatts, 65),
            (CpuUnverifiedSubmissionField.SmuStapmMilliwatts, CpuSmuLimitField.StapmMilliwatts, 55000),
            (CpuUnverifiedSubmissionField.SmuFastPptMilliwatts, CpuSmuLimitField.FastPptMilliwatts, 60000),
            (CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts, CpuSmuLimitField.SlowPptMilliwatts, 65000),
            (CpuUnverifiedSubmissionField.SmuVrmMilliamps, CpuSmuLimitField.VrmMilliamps, 120000),
            (CpuUnverifiedSubmissionField.SmuRsmuTemperatureC, CpuSmuLimitField.RsmuTemperatureC, 85)
        };
        foreach (var item in cases)
        {
            var reference = new PresetSubmissionReference(key, 7, item.Field, item.Value);
            var operation = Guid.NewGuid();
            foreach (var confirmed in new[] { false, true })
            {
                var command = CpuPresetSubmissionCommandFactory.Create(reference, operation, confirmed);
                Assert.IsNotNull(command);
                Assert.AreEqual(operation, command.OperationId);
                if (command is SubmitCpuOemLimitCommand oem)
                {
                    Assert.AreEqual(item.Target, oem.Field);
                    Assert.AreEqual(item.Value, oem.Value);
                    Assert.AreEqual(confirmed, oem.RiskConfirmed);
                    Assert.AreEqual(reference, oem.PresetSubmission);
                }
                else
                {
                    Assert.IsInstanceOfType<SubmitCpuSmuLimitCommand>(command);
                    var smu = (SubmitCpuSmuLimitCommand)command;
                    Assert.AreEqual(item.Target, smu.Field);
                    Assert.AreEqual(item.Value, smu.Value);
                    Assert.AreEqual(confirmed, smu.RiskConfirmed);
                    Assert.AreEqual(reference, smu.PresetSubmission);
                }
            }
        }
        Assert.IsNull(CpuPresetSubmissionCommandFactory.Create(new(key, 7, (CpuUnverifiedSubmissionField)int.MaxValue, 1), Guid.NewGuid(), true));
    }

    [TestMethod]
    public async Task Requires_confirmation_and_stops_on_stale_state_or_unknown_reply()
    {
        var preset = DefaultControlPresets.Create(ControlPageId.Performance, PresetKey.Create(ControlModeId.Office, 1)) with
        { Revision = 3, CpuUnverifiedSubmissions = [new(CpuUnverifiedSubmissionField.OemSplWatts, 55), new(CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts, 60000)] };
        var sent = new List<HardwareCommand>();
        Task<CommandResult> Send(HardwareCommand command, CancellationToken _)
        {
            sent.Add(command);
            return Task.FromResult(new CommandResult(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { SubmissionStatus = "SubmittedUnverified", Mutation = HardwareMutation.Changed });
        }
        Assert.AreEqual("NotSubmitted", (await CpuPresetUnverifiedExecutor.ExecuteAsync(preset, false, () => true, Send, default)).Status);
        int calls = 0;
        var stale = await CpuPresetUnverifiedExecutor.ExecuteAsync(preset, true, () => ++calls == 1, Send, default);
        Assert.AreEqual("Stale", stale.Status);
        Assert.AreEqual(1, stale.Submitted);
        Assert.IsInstanceOfType<SubmitCpuOemLimitCommand>(sent.Single());
        sent.Clear();
        var unknown = await CpuPresetUnverifiedExecutor.ExecuteAsync(preset, true, () => true,
            (command, _) => { sent.Add(command); throw new IOException("reply lost"); }, default);
        Assert.AreEqual("Unknown", unknown.Status);
        Assert.AreEqual(1, sent.Count);
        sent.Clear();
        var success = await CpuPresetUnverifiedExecutor.ExecuteAsync(preset, true, () => true, Send, default);
        Assert.AreEqual("SubmittedUnverified", success.Status);
        Assert.AreEqual(2, success.Submitted);
        Assert.IsInstanceOfType<SubmitCpuSmuLimitCommand>(sent[1]);
        Assert.AreEqual(3, ((SubmitCpuSmuLimitCommand)sent[1]).PresetSubmission!.Revision);
    }
}
