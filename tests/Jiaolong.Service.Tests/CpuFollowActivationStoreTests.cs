using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class CpuFollowActivationStoreTests
{
    [TestMethod]
    public async Task Same_target_survives_configuration_changes_and_reopen_but_returning_target_is_new()
    {
        var root = NewRoot();
        try
        {
            var service = Guid.NewGuid();
            var client = Guid.NewGuid();
            var store = new CpuFollowActivationStore(root, service);
            var a = new PresetKey(ControlModeId.Office, 1);
            var page = new PresetKey(ControlModeId.Gaming, 3);
            var first = await store.GetOrCreateAsync(client, 1, a, page, 2, 3, CancellationToken.None);
            var repeated = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
                store.GetOrCreateAsync(client, 1, a, page, 2, 4, CancellationToken.None)));
            Assert.IsTrue(repeated.All(value => value == first));
            var reopened = new CpuFollowActivationStore(root, service);
            Assert.AreEqual(first, await reopened.ReadCurrentAsync(client, 1, CancellationToken.None));
            var second = await reopened.GetOrCreateAsync(client, 1, a with { Slot = 2 }, page, 2, 4, CancellationToken.None);
            var third = await reopened.GetOrCreateAsync(client, 1, a, page, 2, 4, CancellationToken.None);
            Assert.AreNotEqual(first.ActivationId, third.ActivationId);
            Assert.AreEqual(second.ActivationId, third.PreviousActivationId);
            var changedPage = await reopened.GetOrCreateAsync(client, 1, a, page with { Slot = 2 }, 2, 4, CancellationToken.None);
            var changedRevision = await reopened.GetOrCreateAsync(client, 1, a, page with { Slot = 2 }, 3, 4, CancellationToken.None);
            Assert.AreNotEqual(third.ActivationId, changedPage.ActivationId);
            Assert.AreNotEqual(changedPage.ActivationId, changedRevision.ActivationId);
            var noCpuPage = await reopened.GetOrCreateAsync(client, 1, a with { Slot = 2 }, null, null, 4, CancellationToken.None);
            var returned = await reopened.GetOrCreateAsync(client, 1, a, page with { Slot = 2 }, 3, 4, CancellationToken.None);
            Assert.IsNull(noCpuPage.TargetPresetKey);
            Assert.AreNotEqual(changedRevision.ActivationId, returned.ActivationId);
            Assert.AreEqual(noCpuPage.ActivationId, returned.PreviousActivationId);
            var saved = await new AtomicJsonStore(root, CpuFollowActivationStore.FileName)
                .ReadAsync<CpuFollowActivationSnapshot>(CancellationToken.None);
            Assert.AreEqual(7, saved!.History.Length);
            Assert.AreEqual(first, saved.History[0]);
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task Different_service_client_or_epoch_cannot_inherit_or_replace_activation()
    {
        var root = NewRoot();
        try
        {
            var service = Guid.NewGuid();
            var client = Guid.NewGuid();
            var store = new CpuFollowActivationStore(root, service);
            var target = new PresetKey(ControlModeId.Office, 1);
            var first = await store.GetOrCreateAsync(client, 1, target, target, 0, 0, CancellationToken.None);
            var path = Path.Combine(root, CpuFollowActivationStore.FileName);
            var evidence = await File.ReadAllTextAsync(path);
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.GetOrCreateAsync(Guid.NewGuid(), 1, target, target, 0, 0, CancellationToken.None));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.GetOrCreateAsync(client, 2, target, target, 0, 0, CancellationToken.None));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => new CpuFollowActivationStore(root, Guid.NewGuid()).GetOrCreateAsync(client, 1, target, target, 0, 0, CancellationToken.None));
            Assert.AreEqual(evidence, await File.ReadAllTextAsync(path));
            Assert.AreEqual(first, await store.ReadCurrentAsync(client, 1, CancellationToken.None));
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task Corrupt_or_inconsistent_evidence_is_retained_and_never_replaced()
    {
        var root = NewRoot();
        try
        {
            var service = Guid.NewGuid();
            var client = Guid.NewGuid();
            var store = new CpuFollowActivationStore(root, service);
            var target = new PresetKey(ControlModeId.Office, 1);
            var first = await store.GetOrCreateAsync(client, 1, target, target, 0, 0, CancellationToken.None);
            var json = new AtomicJsonStore(root, CpuFollowActivationStore.FileName);
            await json.WriteAsync(new CpuFollowActivationSnapshot(1, first with { TargetRevision = 1 }, [first]), CancellationToken.None);
            var evidence = await File.ReadAllTextAsync(json.FilePath);
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.GetOrCreateAsync(client, 1, target, target, 0, 0, CancellationToken.None));
            Assert.AreEqual(evidence, await File.ReadAllTextAsync(json.FilePath));
            await File.WriteAllTextAsync(json.FilePath, "null");
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.GetOrCreateAsync(client, 1, target, target, 0, 0, CancellationToken.None));
            Assert.AreEqual("null", await File.ReadAllTextAsync(json.FilePath));
        }
        finally { Directory.Delete(root, true); }
    }

    private static string NewRoot() => Path.Combine(Path.GetTempPath(), "JiaolongCpuFollowActivationTests", Guid.NewGuid().ToString("N"));
}
