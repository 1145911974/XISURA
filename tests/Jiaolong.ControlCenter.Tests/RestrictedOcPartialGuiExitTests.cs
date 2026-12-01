using System.Reflection;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class RestrictedOcPartialGuiExitTests
{
    [TestMethod]
    public async Task Restricted_partial_result_can_close_gui_only_after_dynamic_release_and_exact_service_status()
    {
        var id = Guid.NewGuid();
        var partial = new CommandResult(id, CommandState.RecoveryRequired,
            null, RequiredUserAction.None, ServiceError.Create(ErrorCode.RollbackFailed, id, true), false)
            { RestorationStatus = "RestrictedOcPartialExitRetained",
                ClientSession = new(Guid.NewGuid(), 1, new string('A', 64), DateTimeOffset.UtcNow) };
        var order = new List<string>();
        var result = await ClientSessionExitRecovery.RunAsync(
            () => { order.Add("stopDynamicBranch"); return Task.CompletedTask; },
            () => { order.Add("endSession"); return Task.FromResult<CommandResult?>(partial); },
            _ => Assert.Fail("Unexpected release failure"));
        CollectionAssert.AreEqual(new[] { "stopDynamicBranch", "endSession" }, order);
        var check = typeof(ClientSessionExitRecovery).GetMethod("CanCloseGui", BindingFlags.Static | BindingFlags.Public);
        Assert.IsNotNull(check, "Window shutdown needs one explicit result policy without marking recovery Completed");
        bool CanClose(CommandResult? value) => (bool)check.Invoke(null, [value])!;
        Assert.IsTrue(CanClose(result));
        Assert.IsFalse(CanClose(partial with { RestorationStatus = null }));
        Assert.IsFalse(CanClose(partial with { RestorationStatus = "CpuOcUnverifiedRetained" }));
        Assert.IsFalse(CanClose(partial with { State = CommandState.Rejected }));
        Assert.IsFalse(CanClose(partial with { Error = ServiceError.Create(ErrorCode.ConflictDetected, id, false) }));
        Assert.IsFalse(CanClose(partial with { ClientSession = null }));
        Assert.IsFalse(CanClose(partial with { ClientSession = partial.ClientSession! with { SessionId = Guid.Empty } }));
        Assert.IsFalse(CanClose(partial with { ClientSession = partial.ClientSession! with { DeviceKey = "invalid" } }));
        Assert.AreEqual(CommandState.RecoveryRequired, result!.State);
    }

    [TestMethod]
    public async Task Partial_exit_cannot_detach_when_turbo_release_fails()
    {
        var id = Guid.NewGuid();
        var partial = new CommandResult(id, CommandState.RecoveryRequired, null, RequiredUserAction.None,
            ServiceError.Create(ErrorCode.RollbackFailed, id, true), false)
        {
            RestorationStatus = "RestrictedOcPartialExitRetained",
            ClientSession = new(Guid.NewGuid(), 1, new string('A', 64), DateTimeOffset.UtcNow)
        };
        var logged = false;
        var result = await ClientSessionExitRecovery.RunAsync(
            () => throw new InvalidOperationException("release failed"),
            () => Task.FromResult<CommandResult?>(partial), _ => logged = true);
        Assert.IsTrue(logged);
        Assert.IsFalse(ClientSessionExitRecovery.CanCloseGui(result));
        Assert.AreEqual(CommandState.RecoveryRequired, result!.State);
    }
}
