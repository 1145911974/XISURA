using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Cpu_follow_attempt_query_returns_only_exact_current_activation_evidence()
    {
        using var fixture = new Fixture();
        var setup = await CreateCpuDispatchSetup(fixture);
        var prepared = await setup.Runtime.PrepareCpuFollowTargetAsync(fixture.Owner.UserSid, setup.Revision,
            setup.Binding.Key, CancellationToken.None);
        Assert.IsNotNull(prepared);
        var activation = prepared.Value.Activation;
        Assert.IsNull(await setup.Runtime.ReadCpuFollowAttemptAsync(activation, setup.Binding, CancellationToken.None));
        var root = Path.Combine(fixture.Root, "cpu-follow", activation.ServiceSessionId.ToString("N"),
            activation.ClientSessionId.ToString("N"), activation.HardwareEpoch.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var store = new CpuFollowFieldAttemptStore(root, activation.ServiceSessionId);
        var reserved = await store.ReserveAsync(activation, setup.Binding, Guid.NewGuid(), CancellationToken.None);
        Assert.AreEqual(reserved.Attempt, await setup.Runtime.ReadCpuFollowAttemptAsync(activation, setup.Binding, CancellationToken.None));
        var unknown = await store.RecordOutcomeAsync(activation, setup.Binding, reserved.Attempt.OperationId,
            CpuFollowFieldAttemptState.Unknown, CancellationToken.None);
        Assert.AreEqual(unknown, await setup.Runtime.ReadCpuFollowAttemptAsync(activation, setup.Binding, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => setup.Runtime.ReadCpuFollowAttemptAsync(activation,
            setup.Binding with { Value = setup.Binding.Value + 1 }, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => setup.Runtime.ReadCpuFollowAttemptAsync(
            activation with { HardwareEpoch = activation.HardwareEpoch + 1 }, setup.Binding, CancellationToken.None));
        var changed = await setup.Runtime.PrepareCpuFollowTargetAsync(fixture.Owner.UserSid, setup.Revision,
            new PresetKey(ControlModeId.Gaming, 2), CancellationToken.None);
        Assert.IsNotNull(changed);
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => setup.Runtime.ReadCpuFollowAttemptAsync(activation, setup.Binding, CancellationToken.None));
        Assert.AreEqual(0, setup.Provider.Writes);
    }
}
