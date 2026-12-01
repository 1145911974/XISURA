using System.Reflection;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    private static async Task<ClientControlSessionHandle> BeginOcAdoption(Fixture fixture)
    {
        var first = await fixture.Begin(null);
        var previous = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, previous);
        Assert.AreEqual(CommandState.Applied, (await fixture.End(first)).State);
        return await fixture.Begin(null);
    }

    private static async Task<Guid> InspectOc(Fixture fixture, ClientControlSessionHandle handle)
    {
        var result = await fixture.Write(new InspectCpuOcOwnershipCommand(Guid.NewGuid()), handle);
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        Assert.IsNotNull(result.CpuOcAdoptionPreview);
        Assert.AreEqual(1, result.CpuOcAdoptionPreview.Items.Length);
        Assert.AreEqual("SubmittedUnverified", result.CpuOcAdoptionPreview.Items[0].Status);
        return result.CpuOcAdoptionPreview.ChallengeId;
    }

    [TestMethod]
    public async Task Oc_adoption_command_accepts_same_owner_confirmation_without_hardware_write_and_challenge_is_single_use()
    {
        using var fixture = new Fixture();
        var handle = await BeginOcAdoption(fixture);
        int writes = fixture.Provider.WriteCount;
        var challenge = await InspectOc(fixture, handle);
        var result = await fixture.Write(new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), challenge, true), handle);
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        Assert.AreEqual("CpuOcOwnershipAdoptedUnverified", result.RestorationStatus);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        Assert.AreEqual(CpuOcAdmission.SameOwnerSubmitted, await CpuOcOwnershipGuard.AssessForNewSubmissionAsync(
            fixture.Root, session.ServiceSessionId, session.Handle.SessionId, session.Handle.HardwareEpoch,
            session.OwnerSid, session.Identity, CancellationToken.None));
        var replay = await fixture.Write(new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), challenge, true), handle);
        Assert.AreNotEqual(CommandState.Applied, replay.State);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }

    [TestMethod]
    public async Task Oc_adoption_command_rejects_unconfirmed_and_unauthorized_requests_without_hardware_write()
    {
        using var fixture = new Fixture();
        var handle = await BeginOcAdoption(fixture);
        int writes = fixture.Provider.WriteCount;
        var challenge = await InspectOc(fixture, handle);
        var noConfirmation = await fixture.Write(new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), challenge, false), handle);
        Assert.AreNotEqual(CommandState.Applied, noConfirmation.State);
        var other = fixture.Owner with { UserSid = "S-1-5-21-2" };
        var command = new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), challenge, true) { ClientSessionId = handle.SessionId };
        var unauthorized = await fixture.Runtime.ExecuteAsync(command, CancellationToken.None, other.ConnectionId, other.UserSid, other);
        Assert.AreEqual(ErrorCode.UnauthorizedClient, unauthorized.Error!.Code);
        var anonymous = await fixture.Runtime.ExecuteAsync(command with { OperationId = Guid.NewGuid() }, CancellationToken.None);
        Assert.AreNotEqual(CommandState.Applied, anonymous.State);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.IsTrue(await CpuOcOwnershipGuard.HasBlockingEvidenceAsync(fixture.Root, CancellationToken.None));
    }

    [TestMethod]
    public async Task Oc_adoption_command_rejects_expired_challenge_without_hardware_write()
    {
        using var fixture = new Fixture();
        var handle = await BeginOcAdoption(fixture);
        int writes = fixture.Provider.WriteCount;
        var challenge = await InspectOc(fixture, handle);
        var field = typeof(HomeServiceRuntime).GetField("ocAdoptionChallenge", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var value = field.GetValue(fixture.Runtime)!;
        value.GetType().GetProperty("ExpiresAtUtc")!.SetValue(value, DateTimeOffset.UtcNow.AddMinutes(-1));
        var result = await fixture.Write(new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), challenge, true), handle);
        Assert.AreNotEqual(CommandState.Applied, result.State);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.IsTrue(await CpuOcOwnershipGuard.HasBlockingEvidenceAsync(fixture.Root, CancellationToken.None));
    }

    [TestMethod]
    public async Task Oc_adoption_command_rejects_changed_evidence_and_consumes_challenge()
    {
        using var fixture = new Fixture();
        var handle = await BeginOcAdoption(fixture);
        int writes = fixture.Provider.WriteCount;
        var challenge = await InspectOc(fixture, handle);
        string path = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
        byte[] original = await File.ReadAllBytesAsync(path);
        await File.WriteAllTextAsync(path, "{}");
        var result = await fixture.Write(new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), challenge, true), handle);
        Assert.AreNotEqual(CommandState.Applied, result.State);
        await File.WriteAllBytesAsync(path, original);
        var replay = await fixture.Write(new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), challenge, true), handle);
        Assert.AreNotEqual(CommandState.Applied, replay.State);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.IsTrue(await CpuOcOwnershipGuard.HasBlockingEvidenceAsync(fixture.Root, CancellationToken.None));
    }

    [TestMethod]
    public async Task Oc_adoption_command_rejects_closing_session_without_hardware_write()
    {
        using var fixture = new Fixture();
        var handle = await BeginOcAdoption(fixture);
        int writes = fixture.Provider.WriteCount;
        var challenge = await InspectOc(fixture, handle);
        Assert.AreEqual(CommandState.Applied, (await fixture.Runtime.FreezeClientSessionWritesAsync(
            Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        var result = await fixture.Write(new AdoptCpuOcOwnershipCommand(Guid.NewGuid(), challenge, true), handle);
        Assert.AreNotEqual(CommandState.Applied, result.State);
        var inspect = await fixture.Write(new InspectCpuOcOwnershipCommand(Guid.NewGuid()), handle);
        Assert.AreNotEqual(CommandState.Applied, inspect.State);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.IsTrue(await CpuOcOwnershipGuard.HasBlockingEvidenceAsync(fixture.Root, CancellationToken.None));
    }
}
