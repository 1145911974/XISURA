using System.Reflection;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

public sealed partial class HomeControlSessionTests
{
    [TestMethod]
    public async Task Queued_preset_submission_rechecks_guard_before_dispatch()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        string name = "Xisura-preset-guard-" + Guid.NewGuid().ToString("N");
        await using var server = new ReconnectServer(name, CreateState(PerformanceMode.Turbo));
        using var paths = new ManagedSessionTestPaths();
        await using var session = new HomeControlSession(new ControlCenterClient(name), new RecordingRadioController(),
            new AppliedConfigurationRestore(paths), new DeviceSchedulingBaselineStore(paths), manageClientSession: true);
        await session.StartAsync(deadline.Token);
        var gate = (SemaphoreSlim)typeof(HomeControlSession).GetField("controlStateGate", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        await gate.WaitAsync(deadline.Token);
        bool current = true;
        var command = new SubmitCpuSmuLimitCommand(Guid.NewGuid(), CpuSmuLimitField.StapmMilliwatts, 55000, true);
        var pending = session.ExecuteAsync(command, deadline.Token, CancellationToken.None, _ => Task.FromResult(current));
        current = false;
        gate.Release();
        var result = await pending;
        Assert.AreEqual(CommandState.Rejected, result.State);
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        Assert.AreEqual(0, server.Commands.Count(c => c is SubmitCpuSmuLimitCommand));
    }
}
