using System.Security.Cryptography;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Restricted_oc_preview_distinguishes_not_required_from_corrupt_evidence()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        int writes = fixture.Provider.WriteCount;
        var empty = await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle);
        Assert.AreEqual(CommandState.Applied, empty.State);
        Assert.AreEqual("RestrictedExitNotRequired", empty.SubmissionStatus);
        Assert.IsNull(empty.RestrictedOcExitPreview);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        var consistent = await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle);
        Assert.AreEqual(CommandState.Applied, consistent.State);
        Assert.AreEqual("RestrictedExitNotRequired", consistent.SubmissionStatus);
        Assert.IsNull(consistent.RestrictedOcExitPreview);
        string record = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
        await File.WriteAllTextAsync(record, "{}");
        var corrupt = await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle);
        Assert.AreNotEqual(CommandState.Applied, corrupt.State);
        Assert.IsNull(corrupt.RestrictedOcExitPreview);
        Assert.IsNull(corrupt.SubmissionStatus);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.IsFalse(Directory.Exists(Path.Combine(fixture.Root, "restricted-oc-exits")));
    }

    [TestMethod]
    public async Task Restricted_oc_preview_checks_total_bytes_before_parsing_and_preserves_files()
    {
        using var fixture = new Fixture();
        await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        string directory = Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName);
        string record = Directory.GetFiles(directory, "*.json").Single();
        await File.WriteAllTextAsync(record, "invalid-json");
        byte[] contents = new byte[1024 * 1024];
        for (int index = 0; index < 8; index++)
            await File.WriteAllBytesAsync(Path.Combine(directory, index + ".extra"), contents);
        var before = Directory.GetFiles(fixture.Root, "*", SearchOption.AllDirectories)
            .ToDictionary(path => path, path => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))));
        var error = await Assert.ThrowsExactlyAsync<InvalidDataException>(() =>
            RestrictedOcExitEvidenceStore.ReadPreviewAsync(fixture.Root, session, CancellationToken.None));
        Assert.AreEqual("restrictedExitEvidenceTooLarge", error.Message);
        CollectionAssert.AreEquivalent(before.Keys.ToArray(), Directory.GetFiles(fixture.Root, "*", SearchOption.AllDirectories));
        foreach (var file in before)
            Assert.AreEqual(file.Value, Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(file.Key))));
    }

    [TestMethod]
    public async Task Restricted_oc_preview_allows_authenticated_closing_owner_but_rejects_foreign_process()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        string record = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
        await File.WriteAllTextAsync(record, (await File.ReadAllTextAsync(record)).Replace("SubmittedUnverified", "Unknown", StringComparison.Ordinal));
        Assert.AreEqual(CommandState.Applied, (await fixture.Runtime.FreezeClientSessionWritesAsync(
            Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        int writes = fixture.Provider.WriteCount;
        var foreign = fixture.Owner with { ProcessId = fixture.Owner.ProcessId + 1 };
        var denied = await fixture.Runtime.ExecuteAsync(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false)
            { ClientSessionId = handle.SessionId }, CancellationToken.None, foreign.ConnectionId, foreign.UserSid, foreign);
        Assert.AreNotEqual(CommandState.Applied, denied.State);
        Assert.IsNull(denied.RestrictedOcExitPreview);
        var result = await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle);
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.IsNotNull(result.RestrictedOcExitPreview);
        Assert.AreEqual(ClientControlSessionPhase.Closing,
            (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }

    [TestMethod]
    public async Task Restricted_oc_preview_checks_file_limits_before_parsing_evidence()
    {
        foreach (bool oversized in new[] { false, true })
        {
            using var fixture = new Fixture();
            await fixture.Begin(null);
            var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
            await SeedOcEvidence(fixture, session);
            string directory = Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName);
            string record = Directory.GetFiles(directory, "*.json").Single();
            await File.WriteAllTextAsync(record, oversized ? new string('!', 1024 * 1024 + 1) : "invalid-json");
            if (!oversized)
                for (int index = 0; index < 1024; index++)
                    await File.WriteAllTextAsync(Path.Combine(directory, index + ".extra"), "");
            var error = await Assert.ThrowsExactlyAsync<InvalidDataException>(() =>
                RestrictedOcExitEvidenceStore.ReadPreviewAsync(fixture.Root, session, CancellationToken.None));
            Assert.AreEqual("restrictedExitEvidenceTooLarge", error.Message);
        }
    }

    [TestMethod]
    public async Task Restricted_oc_preview_binds_policy_and_files_without_disk_or_hardware_changes()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        string record = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
        await File.WriteAllTextAsync(record, (await File.ReadAllTextAsync(record)).Replace("SubmittedUnverified", "Unknown", StringComparison.Ordinal));
        var before = Directory.GetFiles(fixture.Root, "*", SearchOption.AllDirectories)
            .ToDictionary(path => path, path => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))));
        int writes = fixture.Provider.WriteCount;
        foreach (bool keep in new[] { false, true })
        {
            var result = await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), keep), handle);
            Assert.AreEqual(CommandState.Applied, result.State);
            Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
            var preview = result.RestrictedOcExitPreview;
            Assert.IsNotNull(preview);
            Assert.AreEqual(keep, preview.KeepChanges);
            Assert.AreEqual("Unknown", preview.Status);
            Assert.AreNotEqual(Guid.Empty, preview.ChallengeId);
            Assert.IsTrue(preview.Files.Any(file => file.Sha256 == before[record]));
        }
        CollectionAssert.AreEquivalent(before.Keys.ToArray(), Directory.GetFiles(fixture.Root, "*", SearchOption.AllDirectories));
        foreach (var file in before)
            Assert.AreEqual(file.Value, Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(file.Key))));
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.IsFalse(ControlExecutionCoordinator.IsManaged(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false)));
    }

    [TestMethod]
    public async Task Restricted_oc_preview_accepts_consistent_evidence_and_rejects_foreign_client()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        int writes = fixture.Provider.WriteCount;
        var consistent = await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false), handle);
        Assert.AreEqual(CommandState.Applied, consistent.State);
        Assert.AreEqual("RestrictedExitNotRequired", consistent.SubmissionStatus);
        var foreign = fixture.Owner with { UserSid = "S-1-5-21-2" };
        var result = await fixture.Runtime.ExecuteAsync(new InspectRestrictedOcExitCommand(Guid.NewGuid(), false)
            { ClientSessionId = handle.SessionId }, CancellationToken.None, foreign.ConnectionId, foreign.UserSid, foreign);
        Assert.IsNull(result.RestrictedOcExitPreview);
        Assert.AreNotEqual(CommandState.Applied, result.State);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
    }
}
