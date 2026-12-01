using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong.Service.Storage;
using System.Text.Json;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Restricted_oc_confirmation_ack_retry_preserves_original_binding_and_rejects_changed_decision()
    {
        using var fixture = new Fixture();
        var (handle, record) = await PrepareRestrictedConfirmation(fixture);
        var preview = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle)).RestrictedOcExitPreview!;
        var first = new ConfirmRestrictedOcExitCommand(Guid.NewGuid(), preview.ChallengeId, false, true);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(first, handle)).State);
        string path = Path.Combine(fixture.Root, "restricted-oc-exits", handle.SessionId.ToString("N") + ".json");
        byte[] original = await File.ReadAllBytesAsync(path);
        int writes = fixture.Provider.WriteCount;
        var retryPreview = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle)).RestrictedOcExitPreview!;
        Assert.AreNotEqual(preview.ChallengeId, retryPreview.ChallengeId);
        var retry = await fixture.Write(new ConfirmRestrictedOcExitCommand(Guid.NewGuid(), retryPreview.ChallengeId, false, true), handle);
        Assert.AreEqual(CommandState.Applied, retry.State);
        CollectionAssert.AreEqual(original, await File.ReadAllBytesAsync(path));
        var otherChoice = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), true), handle)).RestrictedOcExitPreview!;
        Assert.AreNotEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(
            Guid.NewGuid(), otherChoice.ChallengeId, true, true), handle)).State);
        await File.AppendAllTextAsync(record, " ");
        var changedEvidence = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle)).RestrictedOcExitPreview!;
        Assert.AreNotEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(
            Guid.NewGuid(), changedEvidence.ChallengeId, false, true), handle)).State);
        CollectionAssert.AreEqual(original, await File.ReadAllBytesAsync(path));
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }

    [TestMethod]
    public async Task Restricted_oc_decision_verification_allows_only_bound_active_to_closing_transition()
    {
        using var fixture = new Fixture();
        var (handle, record) = await PrepareRestrictedConfirmation(fixture);
        var preview = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle)).RestrictedOcExitPreview!;
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(
            Guid.NewGuid(), preview.ChallengeId, false, true), handle)).State);
        var active = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        var first = await RestrictedOcExitEvidenceStore.VerifyDecisionAsync(fixture.Root, active, CancellationToken.None);
        Assert.AreEqual(2, first.SchemaVersion);
        Assert.AreEqual(CommandState.Applied, (await fixture.Runtime.FreezeClientSessionWritesAsync(
            Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        var closing = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        var before = Directory.GetFiles(fixture.Root, "*", SearchOption.AllDirectories)
            .ToDictionary(path => path, File.ReadAllBytes);
        var verified = await RestrictedOcExitEvidenceStore.VerifyDecisionAsync(fixture.Root, closing, CancellationToken.None);
        Assert.AreEqual(first.Binding, verified.Binding);
        foreach (var invalid in new[]
        {
            closing with { OwnerSid = "S-1-5-21-2" },
            closing with { Handle = closing.Handle with { HardwareEpoch = closing.Handle.HardwareEpoch + 1 } },
            closing with { Identity = closing.Identity with { BiosVersion = "other" } },
            closing with { Phase = ClientControlSessionPhase.Active },
            closing with { Phase = ClientControlSessionPhase.Completed }
        })
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() =>
                RestrictedOcExitEvidenceStore.VerifyDecisionAsync(fixture.Root, invalid, CancellationToken.None));
        CollectionAssert.AreEquivalent(before.Keys.ToArray(), Directory.GetFiles(fixture.Root, "*", SearchOption.AllDirectories));
        foreach (var file in before) CollectionAssert.AreEqual(file.Value, await File.ReadAllBytesAsync(file.Key));
        await File.AppendAllTextAsync(record, " ");
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() =>
            RestrictedOcExitEvidenceStore.VerifyDecisionAsync(fixture.Root, closing, CancellationToken.None));
    }

    private static async Task<(ClientControlSessionHandle Handle, string Record)> PrepareRestrictedConfirmation(Fixture fixture)
    {
        var handle = await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        string record = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
        await File.WriteAllTextAsync(record, (await File.ReadAllTextAsync(record)).Replace("SubmittedUnverified", "Unknown", StringComparison.Ordinal));
        return (handle, record);
    }

    [TestMethod]
    public async Task Restricted_oc_confirmation_persists_only_bound_decision_without_exit_or_hardware_write()
    {
        foreach (bool closing in new[] { false, true })
        {
            using var fixture = new Fixture();
            var (handle, record) = await PrepareRestrictedConfirmation(fixture);
            if (closing)
                Assert.AreEqual(CommandState.Applied, (await fixture.Runtime.FreezeClientSessionWritesAsync(
                    Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None)).State);
            var preview = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), closing), handle)).RestrictedOcExitPreview!;
            var phase = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase;
            byte[] before = await File.ReadAllBytesAsync(record);
            int writes = fixture.Provider.WriteCount;
            var foreign = fixture.Owner with { ProcessId = fixture.Owner.ProcessId + 1 };
            var denied = await fixture.Runtime.ExecuteAsync(new ConfirmRestrictedOcExitCommand(Guid.NewGuid(), preview.ChallengeId, closing, true)
                { ClientSessionId = handle.SessionId }, CancellationToken.None, foreign.ConnectionId, foreign.UserSid, foreign);
            Assert.AreNotEqual(CommandState.Applied, denied.State);
            Assert.IsFalse(Directory.Exists(Path.Combine(fixture.Root, "restricted-oc-exits")));
            Assert.AreNotEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(
                Guid.NewGuid(), preview.ChallengeId, closing, false), handle)).State);
            Assert.IsFalse(Directory.Exists(Path.Combine(fixture.Root, "restricted-oc-exits")));
            var confirmation = new ConfirmRestrictedOcExitCommand(Guid.NewGuid(), preview.ChallengeId, closing, true);
            var result = await fixture.Write(confirmation, handle);
            Assert.AreEqual(CommandState.Applied, result.State);
            Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
            var decision = await new AtomicJsonStore(Path.Combine(fixture.Root, "restricted-oc-exits"),
                handle.SessionId.ToString("N") + ".json").ReadAsync<RestrictedOcExitEvidence>(CancellationToken.None);
            Assert.IsNotNull(decision);
            Assert.AreEqual(2, decision.SchemaVersion);
            var capture = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
            using var bound = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(fixture.Root,
                "restricted-oc-exits", handle.SessionId.ToString("N") + ".json")));
            var binding = bound.RootElement.GetProperty("binding");
            Assert.AreEqual(capture.ServiceSessionId, binding.GetProperty("serviceSessionId").GetGuid());
            Assert.AreEqual(handle.HardwareEpoch, binding.GetProperty("handle").GetProperty("hardwareEpoch").GetInt64());
            Assert.AreEqual(handle.SessionId, binding.GetProperty("handle").GetProperty("sessionId").GetGuid());
            Assert.IsTrue(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(handle,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)), binding.GetProperty("handle")));
            Assert.AreEqual(capture.OwnerSid, binding.GetProperty("ownerSid").GetString());
            Assert.AreEqual(confirmation.OperationId, binding.GetProperty("confirmationOperationId").GetGuid());
            Assert.AreEqual(preview.ChallengeId, binding.GetProperty("challengeId").GetGuid());
            Assert.AreEqual(64, binding.GetProperty("captureSha256").GetString()!.Length);
            Assert.AreEqual(capture.Phase.ToString(), binding.GetProperty("confirmationPhase").GetString());
            Assert.IsTrue(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(capture.Identity,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)), binding.GetProperty("identity")));
            Assert.AreEqual("Unknown", decision.Status);
            Assert.AreEqual(closing, decision.KeepChanges);
            Assert.AreEqual(preview.Files.Length, decision.Files.Length);
            Assert.AreEqual(phase, (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);
            Assert.AreNotEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(
                Guid.NewGuid(), preview.ChallengeId, closing, true), handle)).State);
            CollectionAssert.AreEqual(before, await File.ReadAllBytesAsync(record));
            Assert.AreEqual(writes, fixture.Provider.WriteCount);
        }
    }

    [TestMethod]
    public async Task Restricted_oc_confirmation_refuses_legacy_decision_without_overwriting_evidence()
    {
        using var fixture = new Fixture();
        var (handle, record) = await PrepareRestrictedConfirmation(fixture);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await RestrictedOcExitEvidenceStore.CaptureAsync(fixture.Root, session, false, CancellationToken.None);
        string path = Path.Combine(fixture.Root, "restricted-oc-exits", handle.SessionId.ToString("N") + ".json");
        byte[] originalDecision = await File.ReadAllBytesAsync(path);
        byte[] originalRecord = await File.ReadAllBytesAsync(record);
        var preview = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle)).RestrictedOcExitPreview!;
        var result = await fixture.Write(new ConfirmRestrictedOcExitCommand(Guid.NewGuid(), preview.ChallengeId, false, true), handle);
        Assert.AreNotEqual(CommandState.Applied, result.State);
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() =>
            RestrictedOcExitEvidenceStore.VerifyDecisionAsync(fixture.Root, session, CancellationToken.None));
        CollectionAssert.AreEqual(originalDecision, await File.ReadAllBytesAsync(path));
        CollectionAssert.AreEqual(originalRecord, await File.ReadAllBytesAsync(record));
    }

    [TestMethod]
    public async Task Restricted_oc_confirmation_rejects_changed_evidence_and_consumes_challenge()
    {
        using var fixture = new Fixture();
        var (handle, record) = await PrepareRestrictedConfirmation(fixture);
        var preview = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle)).RestrictedOcExitPreview!;
        byte[] original = await File.ReadAllBytesAsync(record);
        await File.AppendAllTextAsync(record, " ");
        int writes = fixture.Provider.WriteCount;
        Assert.AreNotEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(
            Guid.NewGuid(), preview.ChallengeId, false, true), handle)).State);
        Assert.IsFalse(Directory.Exists(Path.Combine(fixture.Root, "restricted-oc-exits")));
        await File.WriteAllBytesAsync(record, original);
        Assert.AreNotEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(
            Guid.NewGuid(), preview.ChallengeId, false, true), handle)).State);
        Assert.IsFalse(Directory.Exists(Path.Combine(fixture.Root, "restricted-oc-exits")));
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        var fresh = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle)).RestrictedOcExitPreview!;
        Assert.AreNotEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(
            Guid.NewGuid(), fresh.ChallengeId, true, true), handle)).State);
        Assert.AreNotEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(
            Guid.NewGuid(), fresh.ChallengeId, false, true), handle)).State);
        Assert.IsFalse(Directory.Exists(Path.Combine(fixture.Root, "restricted-oc-exits")));
    }
}
