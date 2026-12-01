using Jiaolong.Contracts.Commands;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Freeze_closes_admission_while_adoption_waits_for_hardware_gate()
    {
        using var fixture = new Fixture();
        var handle = await BeginOcAdoption(fixture);
        var challenge = await InspectOc(fixture, handle);
        int writes = fixture.Provider.WriteCount;
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var held = fixture.Runtime.Execution.WithHardwareGateAsync(async () =>
        {
            entered.SetResult();
            await release.Task;
            return true;
        });
        await entered.Task;
        Task<CommandResult> adopt;
        Task<CommandResult> freeze;
        try
        {
            adopt = fixture.Write(new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), challenge, true), handle);
            freeze = fixture.Runtime.FreezeClientSessionWritesAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None);
        }
        finally { release.SetResult(); }
        await held;
        Assert.AreNotEqual(CommandState.Applied, (await adopt).State);
        Assert.AreEqual(CommandState.Applied, (await freeze).State);
        Assert.IsFalse(File.Exists(Path.Combine(fixture.Root, CpuOcOwnershipGuard.AdoptionName)));
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }

    [TestMethod]
    public async Task Changed_adoption_history_invalidates_challenge_without_another_record()
    {
        using var fixture = new Fixture();
        var handle = await BeginOcAdoption(fixture);
        var challenge = await InspectOc(fixture, handle);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        string hash = (await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(fixture.Root, CancellationToken.None))!;
        await CpuOcOwnershipGuard.AdoptAsync(fixture.Root, session, Guid.NewGuid(), hash, hash, null, true, CancellationToken.None);
        string path = Path.Combine(fixture.Root, CpuOcOwnershipGuard.AdoptionName);
        byte[] original = await File.ReadAllBytesAsync(path);
        int writes = fixture.Provider.WriteCount;
        Assert.AreNotEqual(CommandState.Applied, (await fixture.Write(new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), challenge, true), handle)).State);
        CollectionAssert.AreEqual(original, await File.ReadAllBytesAsync(path));
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }

    [TestMethod]
    public async Task Same_operation_replays_result_but_new_operation_cannot_reuse_challenge()
    {
        using var fixture = new Fixture();
        var handle = await BeginOcAdoption(fixture);
        var challenge = await InspectOc(fixture, handle);
        var command = new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), challenge, true);
        int writes = fixture.Provider.WriteCount;
        var first = await fixture.Write(command, handle);
        Assert.AreEqual(CommandState.Applied, first.State);
        string path = Path.Combine(fixture.Root, CpuOcOwnershipGuard.AdoptionName);
        byte[] original = await File.ReadAllBytesAsync(path);
        var replay = await fixture.Write(command, handle);
        Assert.AreEqual(first, replay);
        Assert.AreNotEqual(CommandState.Applied, (await fixture.Write(command with { OperationId = Guid.NewGuid() }, handle)).State);
        CollectionAssert.AreEqual(original, await File.ReadAllBytesAsync(path));
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }
}
