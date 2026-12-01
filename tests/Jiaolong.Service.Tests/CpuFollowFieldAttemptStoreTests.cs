using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class CpuFollowFieldAttemptStoreTests
{
    [TestMethod]
    public async Task Reservation_survives_reopen_and_never_rearms_any_outcome()
    {
        await WithStore(async (root, session, activation, reference) =>
        {
            var store = new CpuFollowFieldAttemptStore(root, session);
            await store.InitializeAsync(activation.ClientSessionId, activation.HardwareEpoch, CancellationToken.None);
            var operationId = Guid.NewGuid();
            var first = await store.ReserveAsync(activation, reference, operationId, CancellationToken.None);
            Assert.IsTrue(first.Created);
            Assert.AreEqual(operationId, first.Attempt.OperationId);
            Assert.AreEqual(CpuFollowFieldAttemptState.Pending, first.Attempt.State);
            foreach (var state in new[] { CpuFollowFieldAttemptState.SubmittedUnverified, CpuFollowFieldAttemptState.Unknown, CpuFollowFieldAttemptState.NoMutation })
            {
                var target = activation with { ActivationId = Guid.NewGuid() };
                var reserved = await store.ReserveAsync(target, reference, Guid.NewGuid(), CancellationToken.None);
                await store.RecordOutcomeAsync(target, reference, reserved.Attempt.OperationId, state, CancellationToken.None);
                var reopened = new CpuFollowFieldAttemptStore(root, session);
                var replay = await reopened.ReserveAsync(target, reference, Guid.NewGuid(), CancellationToken.None);
                Assert.IsFalse(replay.Created);
                Assert.AreEqual(reserved.Attempt.OperationId, replay.Attempt.OperationId);
                Assert.AreEqual(state, replay.Attempt.State);
            }
            var pending = await store.ReserveAsync(activation, reference, Guid.NewGuid(), CancellationToken.None);
            Assert.IsFalse(pending.Created);
            Assert.AreEqual(first.Attempt.OperationId, pending.Attempt.OperationId);
        });
    }

    [TestMethod]
    public async Task Conflicting_binding_scope_and_operation_are_rejected()
    {
        await WithStore(async (root, session, activation, reference) =>
        {
            var store = new CpuFollowFieldAttemptStore(root, session);
            await store.InitializeAsync(activation.ClientSessionId, activation.HardwareEpoch, CancellationToken.None);
            var reserved = await store.ReserveAsync(activation, reference, Guid.NewGuid(), CancellationToken.None);
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.ReserveAsync(activation, reference with { Value = reference.Value + 1 }, Guid.NewGuid(), CancellationToken.None));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.ReserveAsync(activation with { ConfigurationRevision = 2 }, reference, Guid.NewGuid(), CancellationToken.None));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.ReserveAsync(activation with { ClientSessionId = Guid.NewGuid() }, reference, Guid.NewGuid(), CancellationToken.None));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.ReserveAsync(activation with { ActivationId = Guid.NewGuid() }, reference, reserved.Attempt.OperationId, CancellationToken.None));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.RecordOutcomeAsync(activation, reference, Guid.NewGuid(), CpuFollowFieldAttemptState.Unknown, CancellationToken.None));
            await store.RecordOutcomeAsync(activation, reference, reserved.Attempt.OperationId, CpuFollowFieldAttemptState.Unknown, CancellationToken.None);
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.RecordOutcomeAsync(activation, reference, reserved.Attempt.OperationId, CpuFollowFieldAttemptState.NoMutation, CancellationToken.None));
        });
    }

    [TestMethod]
    public async Task Missing_corrupt_and_incomplete_evidence_does_not_create_attempts()
    {
        await WithStore(async (root, session, activation, reference) =>
        {
            var store = new CpuFollowFieldAttemptStore(root, session);
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.ReserveAsync(activation, reference, Guid.NewGuid(), CancellationToken.None));
            await store.InitializeAsync(activation.ClientSessionId, activation.HardwareEpoch, CancellationToken.None);
            var path = Path.Combine(root, CpuFollowFieldAttemptStore.FileName);
            await File.WriteAllTextAsync(path, "{}");
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.ReserveAsync(activation, reference, Guid.NewGuid(), CancellationToken.None));
            await File.WriteAllTextAsync(path, "null");
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.ReserveAsync(activation, reference, Guid.NewGuid(), CancellationToken.None));
        });
    }

    private static async Task WithStore(Func<string, Guid, CpuFollowActivation, PresetSubmissionReference, Task> test)
    {
        var root = Path.Combine(Path.GetTempPath(), "JiaolongFieldAttemptTests", Guid.NewGuid().ToString("N"));
        var session = Guid.NewGuid();
        var key = new PresetKey(ControlModeId.Office, 1);
        var activation = new CpuFollowActivation(Guid.NewGuid(), session, Guid.NewGuid(), 1, key, key, 1, 1, 1, null, DateTimeOffset.UtcNow);
        try { await test(root, session, activation, new PresetSubmissionReference(key, 1, CpuUnverifiedSubmissionField.OemSplWatts, 35)); }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
