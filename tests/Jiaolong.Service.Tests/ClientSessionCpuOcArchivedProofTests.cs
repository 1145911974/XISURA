using Jiaolong.Contracts.Commands;
using Jiaolong.Service.Home;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Adopted_oc_append_allows_second_exit_and_reopen()
    {
        foreach (bool keepChanges in new[] { false, true })
        {
            using var fixture = new Fixture();
            var first = await fixture.Begin(null);
            var firstSession = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
            await SeedOcEvidence(fixture, firstSession);
            Assert.AreEqual(CommandState.Applied, (await fixture.End(first)).State);
            var second = await fixture.Begin(null);
            var secondSession = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
            string hash = (await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(fixture.Root, CancellationToken.None))!;
            await CpuOcOwnershipGuard.AdoptAsync(fixture.Root, secondSession, Guid.NewGuid(), hash, hash, null, true, CancellationToken.None);
            await SeedOcEvidence(fixture, secondSession);
            var end = await fixture.Runtime.EndClientControlSessionAsync(Guid.NewGuid(), second.SessionId,
                fixture.Owner, CancellationToken.None, keepChanges: keepChanges);
            Assert.AreEqual(CommandState.Applied, end.State);
            var third = await fixture.Begin(null);
            Assert.AreNotEqual(Guid.Empty, third.SessionId);
        }
    }

    [TestMethod]
    public async Task Oc_append_without_adoption_or_with_modified_historical_record_blocks_exit()
    {
        foreach (bool modifyHistory in new[] { false, true })
        {
            using var fixture = new Fixture();
            var first = await fixture.Begin(null);
            var firstSession = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
            await SeedOcEvidence(fixture, firstSession);
            string oldPath = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
            Assert.AreEqual(CommandState.Applied, (await fixture.End(first)).State);
            var second = await fixture.Begin(null);
            var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
            if (modifyHistory)
            {
                string hash = (await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(fixture.Root, CancellationToken.None))!;
                await CpuOcOwnershipGuard.AdoptAsync(fixture.Root, session, Guid.NewGuid(), hash, hash, null, true, CancellationToken.None);
            }
            if (modifyHistory) await SeedOcEvidence(fixture, session);
            else
            {
                var pending = new CpuOcSubmissionEvidence(Guid.NewGuid(), session.ServiceSessionId, session.Handle.SessionId,
                    session.Handle.HardwareEpoch, CpuOcSubmissionKind.Enabled, 1, "Pending")
                    { OwnerSid = session.OwnerSid, Identity = session.Identity };
                bool dispatched = false;
                var rejected = await CpuOcOwnershipGuard.SubmitAsync(fixture.Root, pending, () =>
                {
                    dispatched = true;
                    throw new InvalidOperationException("Unauthorized dispatch");
                }, CancellationToken.None);
                Assert.AreEqual("NoMutation", rejected.SubmissionStatus);
                Assert.IsFalse(dispatched);
                // Simulate an externally inserted, otherwise valid record to exercise archive verification.
                var inserted = pending with { Status = "SubmittedUnverified" };
                await new AtomicJsonStore(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName),
                    inserted.OperationId.ToString("N") + ".json").WriteAsync(inserted, CancellationToken.None);
                await new AtomicJsonStore(fixture.Root, CpuOcOwnershipGuard.IndexName).WriteAsync(inserted, CancellationToken.None);
            }
            if (modifyHistory) await File.WriteAllTextAsync(oldPath, "{}");
            int writes = fixture.Provider.WriteCount;
            Assert.AreEqual(CommandState.RecoveryRequired, (await fixture.End(second)).State);
            Assert.AreEqual(writes, fixture.Provider.WriteCount);
        }
    }
}
