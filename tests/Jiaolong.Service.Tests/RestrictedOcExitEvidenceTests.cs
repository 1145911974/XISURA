using Jiaolong.Service.Home;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Restricted_oc_exit_evidence_records_unknown_and_survives_reopen_for_both_policies()
    {
        foreach (bool keepChanges in new[] { false, true })
        {
            using var fixture = new Fixture();
            await fixture.Begin(null);
            var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
            await SeedOcEvidence(fixture, session);
            string indexPath = Path.Combine(fixture.Root, CpuOcOwnershipGuard.IndexName);
            byte[] originalIndex = await File.ReadAllBytesAsync(indexPath);
            string recordPath = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
            var originalRecord = await File.ReadAllTextAsync(recordPath);
            await File.WriteAllTextAsync(recordPath, originalRecord.Replace("SubmittedUnverified", "Unknown", StringComparison.Ordinal));
            byte[] conflictingRecord = await File.ReadAllBytesAsync(recordPath);
            int writes = fixture.Provider.WriteCount;

            var evidence = await RestrictedOcExitEvidenceStore.CaptureAsync(fixture.Root, session, keepChanges, CancellationToken.None);
            Assert.AreEqual("Unknown", evidence.Status);
            Assert.AreEqual(keepChanges, evidence.KeepChanges);
            var stored = await new AtomicJsonStore(Path.Combine(fixture.Root, "restricted-oc-exits"),
                session.Handle.SessionId.ToString("N") + ".json").ReadAsync<RestrictedOcExitEvidence>(CancellationToken.None);
            Assert.IsNotNull(stored);
            await RestrictedOcExitEvidenceStore.VerifyAsync(fixture.Root, stored, CancellationToken.None);
            CollectionAssert.AreEqual(originalIndex, await File.ReadAllBytesAsync(indexPath));
            CollectionAssert.AreEqual(conflictingRecord, await File.ReadAllBytesAsync(recordPath));
            Assert.AreEqual(writes, fixture.Provider.WriteCount);
            Assert.IsTrue(await CpuOcOwnershipGuard.HasBlockingEvidenceAsync(fixture.Root, CancellationToken.None));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => RestrictedOcExitEvidenceStore.CaptureAsync(
                fixture.Root, session, !keepChanges, CancellationToken.None));
            await File.WriteAllTextAsync(recordPath, "{}");
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => RestrictedOcExitEvidenceStore.VerifyAsync(fixture.Root, stored, CancellationToken.None));
        }
    }

    [TestMethod]
    public async Task Restricted_exit_capture_rejects_a_different_persisted_session_identity()
    {
        using var fixture = new Fixture();
        await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        string record = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
        await File.WriteAllTextAsync(record, (await File.ReadAllTextAsync(record)).Replace("SubmittedUnverified", "Unknown", StringComparison.Ordinal));
        var altered = new[]
        {
            session with { ServiceSessionId = Guid.NewGuid() },
            session with { Handle = session.Handle with { HardwareEpoch = session.Handle.HardwareEpoch + 1 } },
            session with { Handle = session.Handle with { DeviceKey = session.Handle.DeviceKey + "-other" } },
            session with { Identity = session.Identity with { BiosVersion = session.Identity.BiosVersion + "-other" } },
            session with { OwnerSid = session.OwnerSid + "-other" }
        };
        foreach (var candidate in altered)
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => RestrictedOcExitEvidenceStore.CaptureAsync(fixture.Root, candidate, false, CancellationToken.None));
    }

    [TestMethod]
    public async Task Restricted_exit_verify_requires_original_persisted_decision()
    {
        using var fixture = new Fixture();
        await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        string record = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
        await File.WriteAllTextAsync(record, (await File.ReadAllTextAsync(record)).Replace("SubmittedUnverified", "Unknown", StringComparison.Ordinal));
        var evidence = await RestrictedOcExitEvidenceStore.CaptureAsync(fixture.Root, session, false, CancellationToken.None);
        var store = new AtomicJsonStore(Path.Combine(fixture.Root, "restricted-oc-exits"), session.Handle.SessionId.ToString("N") + ".json");
        File.Move(store.FilePath, store.FilePath + ".held");
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => RestrictedOcExitEvidenceStore.VerifyAsync(fixture.Root, evidence, CancellationToken.None));
        File.Move(store.FilePath + ".held", store.FilePath);
        await store.WriteAsync(evidence with { KeepChanges = true }, CancellationToken.None);
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => RestrictedOcExitEvidenceStore.VerifyAsync(fixture.Root, evidence, CancellationToken.None));
    }

    [TestMethod]
    public async Task Index_mismatch_does_not_hide_another_invalid_record()
    {
        using var fixture = new Fixture();
        await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        string directory = Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName);
        string record = Directory.GetFiles(directory, "*.json").Single();
        string invalid = Path.Combine(directory, "zzzz-invalid.json");
        await File.WriteAllTextAsync(record, (await File.ReadAllTextAsync(record)).Replace("SubmittedUnverified", "Unknown", StringComparison.Ordinal));
        File.Copy(record, invalid);
        Assert.AreEqual(record, Directory.GetFiles(directory, "*.json")[0]);

        var error = await Assert.ThrowsExactlyAsync<InvalidDataException>(() =>
            RestrictedOcExitEvidenceStore.CaptureAsync(fixture.Root, session, false, CancellationToken.None));
        Assert.AreEqual("ocEvidenceRecordInvalid", error.Message);
    }

    [TestMethod]
    public async Task Restricted_oc_exit_evidence_refuses_consistent_or_corrupt_records()
    {
        using var fixture = new Fixture();
        await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => RestrictedOcExitEvidenceStore.CaptureAsync(
            fixture.Root, session, false, CancellationToken.None));
        string path = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
        await File.WriteAllTextAsync(path, "{}");
        await Assert.ThrowsAsync<Exception>(async () => await RestrictedOcExitEvidenceStore.CaptureAsync(
            fixture.Root, session, false, CancellationToken.None));
    }
}
