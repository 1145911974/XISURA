using Jiaolong.Service.Home;
using Jiaolong.Service.Storage;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class CpuOcOwnershipGuardTests
{
    [TestMethod]
    public async Task Adoption_requires_confirmed_exact_evidence_and_allows_only_new_owner_session_to_continue()
    {
        string root = Path.Combine(Path.GetTempPath(), "CpuOcAdoption-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var identity = new HardwareIdentity("MRID6-23", "V35", "cpu", "gpu");
            var first = new CpuOcSubmissionEvidence(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1,
                CpuOcSubmissionKind.ClockMhz, 3800, "Pending") { OwnerSid = "owner", Identity = identity };
            Task<CommandResult> Success(CpuOcSubmissionEvidence item) => Task.FromResult(new CommandResult(item.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false) { Mutation = HardwareMutation.Changed });
            Assert.AreEqual("SubmittedUnverified", (await CpuOcOwnershipGuard.SubmitAsync(root, first, () => Success(first), CancellationToken.None)).SubmissionStatus);
            var target = new ClientControlSessionSnapshot(1, Guid.NewGuid(), new(Guid.NewGuid(), 2, "key", DateTimeOffset.UtcNow),
                "owner", 1, 1, 1, identity, new(null, null, null, null, null, null)) { Phase = ClientControlSessionPhase.Active };
            var originalSession = target with { ServiceSessionId = first.ServiceSessionId,
                Handle = target.Handle with { SessionId = first.ClientSessionId, HardwareEpoch = first.HardwareEpoch } };
            string global = (await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(root, CancellationToken.None))!;
            string owner = (await CpuOcOwnershipGuard.ReadOwnerOcEvidenceAsync(root, target.OwnerSid, CancellationToken.None))!;
            var proof = await CpuOcOwnershipGuard.CaptureBlockingProofAsync(root, CancellationToken.None);
            await CpuOcOwnershipGuard.VerifyArchivedProofAsync(root, proof, global, originalSession, target, CancellationToken.None);
            async Task<CpuOcAdoption> Adopt(ClientControlSessionSnapshot capture, string expected, bool confirmed = true) =>
                await CpuOcOwnershipGuard.AdoptAsync(root, capture, Guid.NewGuid(), expected, owner, null, confirmed, CancellationToken.None);
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => Adopt(target, global, false));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => Adopt(target with { OwnerSid = "other" }, global));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => Adopt(target with { Identity = identity with { BiosVersion = "other" } }, global));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => Adopt(target, "stale"));
            await Adopt(target, global);
            Assert.AreEqual(global, await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(root, CancellationToken.None), "Adoption must not alter exit evidence.");
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => Adopt(target, global)); // stale history CAS
            var second = first with { OperationId = Guid.NewGuid(), ServiceSessionId = target.ServiceSessionId,
                ClientSessionId = target.Handle.SessionId, HardwareEpoch = target.Handle.HardwareEpoch, Kind = CpuOcSubmissionKind.VoltageMillivolts, Value = 1000 };
            Assert.AreEqual("SubmittedUnverified", (await CpuOcOwnershipGuard.SubmitAsync(root, second, () => Success(second), CancellationToken.None)).SubmissionStatus);
            await CpuOcOwnershipGuard.VerifyArchivedProofAsync(root, proof, global, originalSession, target, CancellationToken.None);
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => CpuOcOwnershipGuard.VerifyArchivedProofAsync(root, proof, global,
                originalSession, target with { OwnerSid = "different" }, CancellationToken.None));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => CpuOcOwnershipGuard.VerifyArchivedProofAsync(root,
                [proof[0], proof[0]], global, originalSession, target, CancellationToken.None));
            Assert.AreEqual(CpuOcAdmission.Blocked, await CpuOcOwnershipGuard.AssessForNewSubmissionAsync(root, Guid.NewGuid(), Guid.NewGuid(), 2, target.OwnerSid, identity, CancellationToken.None));
            Assert.AreEqual(CpuOcAdmission.SameOwnerSubmitted, await CpuOcOwnershipGuard.AssessForNewSubmissionAsync(root, target.ServiceSessionId, target.Handle.SessionId, 2, target.OwnerSid, identity, CancellationToken.None));
            var unknown = second with { OperationId = Guid.NewGuid() };
            Assert.AreEqual("Unknown", (await CpuOcOwnershipGuard.SubmitAsync(root, unknown, () => throw new IOException("lost"), CancellationToken.None)).SubmissionStatus);
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => CpuOcOwnershipGuard.VerifyArchivedProofAsync(root, proof, global, originalSession, target, CancellationToken.None));
            Assert.AreEqual(CpuOcAdmission.Blocked, await CpuOcOwnershipGuard.AssessForNewSubmissionAsync(root, target.ServiceSessionId, target.Handle.SessionId, 2, target.OwnerSid, identity, CancellationToken.None));
            string unknownGlobal = (await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(root, CancellationToken.None))!;
            string unknownOwner = (await CpuOcOwnershipGuard.ReadOwnerOcEvidenceAsync(root, target.OwnerSid, CancellationToken.None))!;
            string? historyHash = await CpuOcOwnershipGuard.ReadAdoptionHistoryHashAsync(root, CancellationToken.None);
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => CpuOcOwnershipGuard.AdoptAsync(root, target, Guid.NewGuid(),
                unknownGlobal, unknownOwner, historyHash, true, CancellationToken.None));
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task Owner_digest_filters_other_owners_but_rejects_corrupt_global_evidence()
    {
        string root = Path.Combine(Path.GetTempPath(), "CpuOcOwnership-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var own = new CpuOcSubmissionEvidence(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1,
                CpuOcSubmissionKind.ClockMhz, 3800, "SubmittedUnverified") { OwnerSid = "owner-a", Identity = new("MRID6-23", "V35", "cpu", "gpu") };
            var other = own with { OperationId = Guid.NewGuid(), OwnerSid = "owner-b", Status = "Pending" };
            var ownFile = new AtomicJsonStore(Path.Combine(root, CpuOcOwnershipGuard.DirectoryName), own.OperationId.ToString("N") + ".json");
            var otherFile = new AtomicJsonStore(Path.Combine(root, CpuOcOwnershipGuard.DirectoryName), other.OperationId.ToString("N") + ".json");
            var index = new AtomicJsonStore(root, CpuOcOwnershipGuard.IndexName);
            await ownFile.WriteAsync(own, CancellationToken.None);
            await otherFile.WriteAsync(other, CancellationToken.None);
            await index.WriteAsync(other, CancellationToken.None);
            string? digest = await CpuOcOwnershipGuard.ReadOwnerOcEvidenceAsync(root, "owner-a", CancellationToken.None);
            Assert.AreEqual(64, digest!.Length);
            Assert.IsNull(await CpuOcOwnershipGuard.ReadOwnerOcEvidenceAsync(root, "owner-c", CancellationToken.None));
            other = other with { Status = "Unknown", Value = 3900 };
            await otherFile.WriteAsync(other, CancellationToken.None);
            await index.WriteAsync(other, CancellationToken.None);
            Assert.AreEqual(digest, await CpuOcOwnershipGuard.ReadOwnerOcEvidenceAsync(root, "owner-a", CancellationToken.None));
            await File.WriteAllTextAsync(otherFile.FilePath, "{}");
            await Assert.ThrowsExactlyAsync<System.Text.Json.JsonException>(() => CpuOcOwnershipGuard.ReadOwnerOcEvidenceAsync(root, "owner-a", CancellationToken.None));
            Assert.ThrowsExactly<ArgumentException>(() => CpuOcOwnershipGuard.ReadOwnerOcEvidenceAsync(root, " ", CancellationToken.None));
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task Same_owner_can_submit_multiple_fields_but_unknown_blocks_all_sessions()
    {
        string root = Path.Combine(Path.GetTempPath(), "CpuOcOwnership-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var first = new CpuOcSubmissionEvidence(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1,
                CpuOcSubmissionKind.Enabled, 1, "Pending") { OwnerSid = "test-owner", Identity = new("MRID6-23", "V35", "cpu", "gpu") };
            int calls = 0;
            async Task<CommandResult> Dispatch(CpuOcSubmissionEvidence pending, bool loseReply = false) =>
                await CpuOcOwnershipGuard.SubmitAsync(root, pending, () =>
                {
                    calls++;
                    if (loseReply) throw new IOException("lost");
                    return Task.FromResult(new CommandResult(pending.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                        { Mutation = HardwareMutation.Changed });
                }, CancellationToken.None);
            Assert.AreEqual("SubmittedUnverified", (await Dispatch(first)).SubmissionStatus);
            var second = first with { OperationId = Guid.NewGuid(), Kind = CpuOcSubmissionKind.ClockMhz, Value = 3800 };
            Assert.AreEqual("SubmittedUnverified", (await Dispatch(second)).SubmissionStatus);
            var other = second with { OperationId = Guid.NewGuid(), ClientSessionId = Guid.NewGuid() };
            Assert.AreEqual(HardwareMutation.NoMutation, (await Dispatch(other)).Mutation);
            Assert.AreEqual(2, calls);
            var third = first with { OperationId = Guid.NewGuid(), Kind = CpuOcSubmissionKind.VoltageMillivolts, Value = 1000 };
            Assert.AreEqual("Unknown", (await Dispatch(third, loseReply: true)).SubmissionStatus);
            Assert.AreEqual(HardwareMutation.NoMutation, (await Dispatch(third with { OperationId = Guid.NewGuid() })).Mutation);
            Assert.AreEqual(3, calls);
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task Attempted_or_unknown_oc_blocks_across_sessions_but_no_mutation_does_not()
    {
        string root = Path.Combine(Path.GetTempPath(), "CpuOcOwnership-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Assert.IsFalse(await CpuOcOwnershipGuard.HasBlockingEvidenceAsync(root, CancellationToken.None));
            var evidence = new CpuOcSubmissionEvidence(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1,
                CpuOcSubmissionKind.ClockMhz, 3800, "NoMutation") { OwnerSid = "test-owner", Identity = new("MRID6-23", "V35", "cpu", "gpu") };
            var index = new AtomicJsonStore(root, CpuOcOwnershipGuard.IndexName);
            var record = new AtomicJsonStore(Path.Combine(root, CpuOcOwnershipGuard.DirectoryName), evidence.OperationId.ToString("N") + ".json");
            foreach (string status in new[] { "NoMutation", "Pending", "Unknown", "SubmittedUnverified" })
            {
                var saved = evidence with { Status = status };
                await record.WriteAsync(saved, CancellationToken.None);
                await index.WriteAsync(saved, CancellationToken.None);
                Assert.AreEqual(status != "NoMutation", await CpuOcOwnershipGuard.HasBlockingEvidenceAsync(root, CancellationToken.None));
                string? digest = await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(root, CancellationToken.None);
                if (status == "NoMutation") Assert.IsNull(digest);
                else { Assert.AreEqual(64, digest!.Length); Assert.AreEqual(digest, await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(root, CancellationToken.None)); }
                var expected = status switch { "NoMutation" => CpuOcAdmission.Clear, "SubmittedUnverified" => CpuOcAdmission.SameOwnerSubmitted, _ => CpuOcAdmission.Blocked };
                Assert.AreEqual(expected, await CpuOcOwnershipGuard.AssessForNewSubmissionAsync(root, evidence.ServiceSessionId, evidence.ClientSessionId, evidence.HardwareEpoch, evidence.OwnerSid, evidence.Identity!, CancellationToken.None));
                if (status == "SubmittedUnverified")
                {
                    Assert.AreEqual(CpuOcAdmission.Blocked, await CpuOcOwnershipGuard.AssessForNewSubmissionAsync(root, Guid.NewGuid(), evidence.ClientSessionId, 1, evidence.OwnerSid, evidence.Identity!, CancellationToken.None));
                    Assert.AreEqual(CpuOcAdmission.Blocked, await CpuOcOwnershipGuard.AssessForNewSubmissionAsync(root, evidence.ServiceSessionId, Guid.NewGuid(), 1, evidence.OwnerSid, evidence.Identity!, CancellationToken.None));
                    Assert.AreEqual(CpuOcAdmission.Blocked, await CpuOcOwnershipGuard.AssessForNewSubmissionAsync(root, evidence.ServiceSessionId, evidence.ClientSessionId, 2, evidence.OwnerSid, evidence.Identity!, CancellationToken.None));
                    Assert.AreEqual(CpuOcAdmission.Blocked, await CpuOcOwnershipGuard.AssessForNewSubmissionAsync(root, evidence.ServiceSessionId, evidence.ClientSessionId, 1, "different", evidence.Identity!, CancellationToken.None));
                }
            }
            Assert.IsFalse(CpuOcOwnershipGuard.MaySubmit(true, false, false));
            Assert.IsFalse(CpuOcOwnershipGuard.MaySubmit(false, true, false));
            Assert.IsFalse(CpuOcOwnershipGuard.MaySubmit(false, false, true));
            Assert.IsTrue(CpuOcOwnershipGuard.MaySubmit(false, false, false));
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task Missing_mismatched_and_corrupt_evidence_fail_closed_without_deletion()
    {
        string root = Path.Combine(Path.GetTempPath(), "CpuOcOwnership-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var evidence = new CpuOcSubmissionEvidence(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1,
                CpuOcSubmissionKind.Enabled, 1, "NoMutation") { OwnerSid = "test-owner", Identity = new("MRID6-23", "V35", "cpu", "gpu") };
            var index = new AtomicJsonStore(root, CpuOcOwnershipGuard.IndexName);
            var record = new AtomicJsonStore(Path.Combine(root, CpuOcOwnershipGuard.DirectoryName), evidence.OperationId.ToString("N") + ".json");
            await index.WriteAsync(evidence, CancellationToken.None);
            Assert.IsTrue(await CpuOcOwnershipGuard.HasBlockingEvidenceAsync(root, CancellationToken.None));
            await record.WriteAsync(evidence with { Value = 0 }, CancellationToken.None);
            Assert.IsTrue(await CpuOcOwnershipGuard.HasBlockingEvidenceAsync(root, CancellationToken.None));
            await File.WriteAllTextAsync(record.FilePath, "{}");
            Assert.IsTrue(await CpuOcOwnershipGuard.HasBlockingEvidenceAsync(root, CancellationToken.None));
            await Assert.ThrowsExactlyAsync<System.Text.Json.JsonException>(() => CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(root, CancellationToken.None));
            Assert.AreEqual("{}", await File.ReadAllTextAsync(record.FilePath));
        }
        finally { Directory.Delete(root, true); }
    }
}
