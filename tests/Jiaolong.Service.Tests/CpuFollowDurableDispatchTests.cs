using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Cpu_follow_epoch_change_uses_new_stores_and_retains_old_pending_evidence()
    {
        using var fixture = new Fixture();
        var setup = await CreateCpuDispatchSetup(fixture);
        var first = await setup.Runtime.PrepareCpuFollowTargetAsync(fixture.Owner.UserSid, setup.Revision,
            setup.Binding.Key, CancellationToken.None);
        Assert.IsNotNull(first);
        string ScopeRoot(CpuFollowActivation activation) => Path.Combine(fixture.Root, "cpu-follow",
            activation.ServiceSessionId.ToString("N"), activation.ClientSessionId.ToString("N"),
            activation.HardwareEpoch.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var oldRoot = ScopeRoot(first.Value.Activation);
        var attempts = new CpuFollowFieldAttemptStore(oldRoot, first.Value.Activation.ServiceSessionId);
        var pending = await attempts.ReserveAsync(first.Value.Activation, setup.Binding, Guid.NewGuid(), CancellationToken.None);
        Assert.IsTrue(pending.Created);
        var oldFile = Path.Combine(oldRoot, CpuFollowFieldAttemptStore.FileName);
        var before = await File.ReadAllTextAsync(oldFile);

        // Simulate the session's successful epoch rebind without invoking hardware recovery.
        setup.Runtime.Execution.InvalidateHardware();
        var field = typeof(HomeServiceRuntime).GetField("activeClientSession",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var session = (ClientControlSessionSnapshot)field.GetValue(setup.Runtime)!;
        field.SetValue(setup.Runtime, session with { Handle = session.Handle with { HardwareEpoch = setup.Runtime.Execution.HardwareEpoch } });
        var second = await setup.Runtime.PrepareCpuFollowTargetAsync(fixture.Owner.UserSid, setup.Revision,
            setup.Binding.Key, CancellationToken.None);
        Assert.IsNotNull(second);
        Assert.AreNotEqual(first.Value.Activation.HardwareEpoch, second.Value.Activation.HardwareEpoch);
        Assert.AreNotEqual(first.Value.Activation.ActivationId, second.Value.Activation.ActivationId);
        var newRoot = ScopeRoot(second.Value.Activation);
        Assert.AreNotEqual(oldRoot, newRoot);
        Assert.IsTrue(File.Exists(Path.Combine(newRoot, CpuFollowFieldAttemptStore.FileName)));
        Assert.AreEqual(before, await File.ReadAllTextAsync(oldFile));
        var duplicate = await attempts.ReserveAsync(first.Value.Activation, setup.Binding, Guid.NewGuid(), CancellationToken.None);
        Assert.IsFalse(duplicate.Created);
        Assert.AreEqual(CpuFollowFieldAttemptState.Pending, duplicate.Attempt.State);
        Assert.AreEqual(0, setup.Provider.Writes);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Cpu_follow_real_dispatch_persists_outcome_and_rejects_repeated_field(bool loseReply)
    {
        using var fixture = new Fixture();
        var setup = await CreateCpuDispatchSetup(fixture, loseReply);
        await AuthorizeCpuDispatch(setup, fixture);
        await PublishCpuDispatchPage(setup, HomeServiceRuntime.AutomaticCatalogOwner(fixture.Owner.UserSid));
        var prepared = await setup.Runtime.PrepareCpuFollowTargetAsync(fixture.Owner.UserSid, setup.Revision,
            setup.Binding.Key, CancellationToken.None);
        Assert.IsNotNull(prepared);
        var capture = prepared.Value;
        var command = CpuDispatchRequest(setup.Binding);
        var result = await setup.Bridge.ExecuteAutomaticCpuFollowCommandAsync(setup.Runtime, command,
            capture.Intent, capture.Activation, CancellationToken.None);
        Assert.AreEqual(loseReply ? "Unknown" : "SubmittedUnverified", result.SubmissionStatus);
        Assert.AreEqual(1, setup.Provider.Writes);
        var root = Path.Combine(fixture.Root, "cpu-follow", capture.Activation.ServiceSessionId.ToString("N"), capture.Activation.ClientSessionId.ToString("N"),
            capture.Activation.HardwareEpoch.ToString(System.Globalization.CultureInfo.InvariantCulture));
        using var evidence = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(root, CpuFollowFieldAttemptStore.FileName)));
        Assert.AreEqual(1, evidence.RootElement.GetProperty("attempts").GetArrayLength());
        var attempt = evidence.RootElement.GetProperty("attempts")[0];
        Assert.AreEqual(command.OperationId, attempt.GetProperty("operationId").GetGuid());
        Assert.AreEqual((int)(loseReply ? CpuFollowFieldAttemptState.Unknown : CpuFollowFieldAttemptState.SubmittedUnverified),
            attempt.GetProperty("state").GetInt32());
        var replay = await setup.Bridge.ExecuteAutomaticCpuFollowCommandAsync(setup.Runtime, CpuDispatchRequest(setup.Binding),
            capture.Intent, capture.Activation, CancellationToken.None);
        Assert.AreNotEqual(CommandState.Applied, replay.State);
        Assert.AreEqual(1, setup.Provider.Writes);
    }

    [TestMethod]
    public async Task Cpu_follow_real_dispatch_rejects_missing_authorization_and_old_target()
    {
        using var fixture = new Fixture();
        var setup = await CreateCpuDispatchSetup(fixture);
        await PublishCpuDispatchPage(setup, HomeServiceRuntime.AutomaticCatalogOwner(fixture.Owner.UserSid));
        var prepared = await setup.Runtime.PrepareCpuFollowTargetAsync(fixture.Owner.UserSid, setup.Revision,
            setup.Binding.Key, CancellationToken.None);
        Assert.IsNotNull(prepared);
        var capture = prepared.Value;
        var unauthorized = await setup.Bridge.ExecuteAutomaticCpuFollowCommandAsync(setup.Runtime, CpuDispatchRequest(setup.Binding),
            capture.Intent, capture.Activation, CancellationToken.None);
        Assert.AreNotEqual(CommandState.Applied, unauthorized.State);
        Assert.AreEqual(0, setup.Provider.Writes);
        await AuthorizeCpuDispatch(setup, fixture);
        var other = new PresetKey(ControlModeId.Gaming, 2);
        var changed = await setup.Runtime.PrepareCpuFollowTargetAsync(fixture.Owner.UserSid, setup.Revision, other, CancellationToken.None);
        Assert.IsNotNull(changed);
        Assert.IsNull(changed.Value.Activation.TargetPresetKey, "Targets without a followed CPU page must still advance the activation.");
        var stale = await setup.Bridge.ExecuteAutomaticCpuFollowCommandAsync(setup.Runtime, CpuDispatchRequest(setup.Binding),
            capture.Intent, capture.Activation, CancellationToken.None);
        Assert.AreNotEqual(CommandState.Applied, stale.State);
        Assert.AreEqual(0, setup.Provider.Writes);
    }
}
