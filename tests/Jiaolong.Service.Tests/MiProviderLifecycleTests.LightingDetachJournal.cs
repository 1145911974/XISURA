using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Security.Cryptography;
using System.Collections.Concurrent;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Tests;

public sealed partial class MiProviderLifecycleTests
{
    private static readonly ConcurrentDictionary<Guid, ControlExecutionCoordinator> LightingAuthorities = new();
    [TestMethod]
    public async Task Gradient_detach_journal_preserves_bound_target_and_rechecks_real_frame_after_restart()
    {
        string root = Path.Combine(Path.GetTempPath(), "XisuraLightingDetachTests", Guid.NewGuid().ToString("N"));
        try
        {
            var binding = NewLightingBinding();
            using var original = new GradientFixture();
            var frame = await JournalDetach(NewLightingJournal(root), original, binding);
            Assert.AreEqual("Fixed", frame.Effect);
            string path = Path.Combine(root, "lighting-detach.json");
            string saved = await File.ReadAllTextAsync(path);
            using var proof = JsonDocument.Parse(saved);
            Assert.AreEqual("Verified", proof.RootElement.GetProperty("state").GetString());
            Assert.AreEqual("Gradient", proof.RootElement.GetProperty("binding").GetProperty("originalTarget").GetProperty("effect").GetString());
            using var restarted = NewStoppedLightingProvider();
            Assert.AreEqual(frame, await JournalDetach(NewLightingJournal(root), restarted, binding));
            Assert.AreEqual(saved, await File.ReadAllTextAsync(path), "Verified proof must not be overwritten on retry");
            await Assert.ThrowsAsync<IOException>(() => JournalDetach(NewLightingJournal(root), restarted, NewLightingBinding()));
            restarted.Change("color");
            await Assert.ThrowsAsync<IOException>(() => JournalDetach(NewLightingJournal(root), restarted, binding));
            Assert.AreEqual(saved, await File.ReadAllTextAsync(path), "Mismatched ownership or frame cannot rewrite proof");
            restarted.Tick();
            Assert.AreEqual(0, original.Bus.Writes + restarted.Bus.Writes);
            using var changedJournal = NewStoppedLightingProvider();
            changedJournal.Bus.BeforeRead = () => File.WriteAllText(path, "{}");
            await Assert.ThrowsAsync<IOException>(() => JournalDetach(NewLightingJournal(root), changedJournal, binding));
            Assert.AreEqual("{}", await File.ReadAllTextAsync(path), "A changed Verified journal must never be replaced");
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task Gradient_detach_receipt_publish_failure_and_lost_ack_have_distinct_durable_recovery()
    {
        foreach (string fault in new[] { "beforeReceipt", "afterReceipt" })
        {
            string root = Path.Combine(Path.GetTempPath(), "XisuraLightingDetachTests", Guid.NewGuid().ToString("N"));
            try
            {
                var binding = NewLightingBinding();
                using var original = new GradientFixture();
                var journal = NewLightingJournal(root, stage => { if (stage == fault) throw new IOException(fault); });
                await Assert.ThrowsAsync<IOException>(() => JournalDetach(journal, original, binding));
                string path = Path.Combine(root, "lighting-detach.json");
                string saved = await File.ReadAllTextAsync(path);
                using var proof = JsonDocument.Parse(saved);
                Assert.AreEqual(fault == "beforeReceipt" ? "Prepared" : "Receipt", proof.RootElement.GetProperty("state").GetString());
                original.Tick();
                Assert.AreEqual(0, original.Bus.Writes, "Persistence failure cannot restart dynamic writes");
                using var restarted = NewStoppedLightingProvider();
                if (fault == "beforeReceipt")
                {
                    await Assert.ThrowsAsync<IOException>(() => JournalDetach(NewLightingJournal(root), restarted, binding));
                    Assert.AreEqual(saved, await File.ReadAllTextAsync(path), "Missing receipt cannot be reconstructed or overwritten");
                }
                else Assert.AreEqual("Fixed", (await JournalDetach(NewLightingJournal(root), restarted, binding)).Effect);
                restarted.Tick();
                Assert.AreEqual(0, restarted.Bus.Writes);
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
    }

    [TestMethod]
    public async Task Gradient_detach_journal_rejects_untrusted_session_device_epoch_before_preparing()
    {
        string root = Path.Combine(Path.GetTempPath(), "XisuraLightingDetachTests", Guid.NewGuid().ToString("N"));
        try
        {
            using var fixture = new GradientFixture();
            var journal = NewLightingJournal(root);
            var binding = NewLightingBinding();
            await Assert.ThrowsAsync<IOException>(() => JournalDetach(journal, fixture, binding, trusted: false));
            Assert.IsFalse(File.Exists(Path.Combine(root, "lighting-detach.json")),
                "Caller-supplied binding cannot create recovery proof without a trusted session and hardware authority");
            Assert.IsNotNull(fixture.Cache, "Rejected authority cannot change live Gradient ownership");
            Assert.AreEqual(0, fixture.Bus.Writes);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    private static object NewLightingBinding()
    {
        var type = typeof(WindowsHomeHardwareProvider).Assembly.GetType("Jiaolong.Service.Home.LightingDetachBinding");
        Assert.IsNotNull(type, "A detach receipt must bind the original session, recovery plan and hardware");
        var execution = new ControlExecutionCoordinator((_, _, _) => throw new InvalidOperationException(),
            (_, _) => Task.CompletedTask, () => Task.CompletedTask);
        Guid session = Guid.NewGuid(), operation = Guid.NewGuid();
        LightingAuthorities[session] = execution;
        return Activator.CreateInstance(type, [session, operation, "S-1-5-21-test", execution.HardwareEpoch,
            new string('A', 64), new HardwareIdentity("MRID6-23", "MRID6_23_P_V35", "cpu", "gpu"),
            Convert.ToHexString(SHA256.HashData(LightingPlanBytes(session, operation))), GradientFixture.Plan])!;
    }

    private static object NewLightingJournal(string root, Action<string>? fault = null)
    {
        var type = typeof(WindowsHomeHardwareProvider).Assembly.GetType("Jiaolong.Service.Home.LightingDetachJournal");
        Assert.IsNotNull(type, "Gradient detach requires a durable journal");
        return Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, [root, fault], null)!;
    }

    private static GradientFixture NewStoppedLightingProvider()
    {
        var fixture = new GradientFixture();
        typeof(WindowsHomeHardwareProvider).GetField("appliedLighting", Private)!.SetValue(fixture.Provider, null);
        typeof(WindowsHomeHardwareProvider).GetField("lightingController", Private)!.SetValue(fixture.Provider, null);
        return fixture;
    }

    private static byte[] LightingPlanBytes(Guid session, Guid operation) => JsonSerializer.SerializeToUtf8Bytes(new
    { sessionId = session, operationId = operation, steps = new[] { new { key = "lighting", target = SettingRequest.Set(GradientFixture.Plan) } } }, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    [TestMethod]
    public async Task Gradient_detach_bound_entry_rejects_actual_identity_key_epoch_and_pause_generation_changes()
    {
        foreach (string change in new[] { "identity", "deviceKey", "epoch", "pause", "pauseResumeDuringPublish" })
        {
            string root = Path.Combine(Path.GetTempPath(), "XisuraLightingDetachTests", Guid.NewGuid().ToString("N"));
            try
            {
                using var fixture = new GradientFixture();
                var binding = (LightingDetachBinding)NewLightingBinding();
                object journal = NewLightingJournal(root, stage =>
                {
                    if (change == "pauseResumeDuringPublish" && stage == "beforeReceipt")
                    { fixture.Provider.SetBackgroundWorkPaused(true); fixture.Provider.SetBackgroundWorkPaused(false); }
                });
                await Assert.ThrowsAsync<IOException>(() => JournalDetach(journal, fixture, binding, beforeDispatch: () =>
                {
                    switch (change)
                    {
                        case "identity":
                            typeof(WindowsHomeHardwareProvider).GetField("identity", Private)!.SetValue(fixture.Provider,
                                binding.Identity with { BoardProduct = "different-board" }); break;
                        case "deviceKey":
                            typeof(WindowsHomeHardwareProvider).GetField("lightingDetachDeviceKeyReader", Private)!.SetValue(fixture.Provider,
                                (Func<HardwareIdentity, CancellationToken, Task<string?>>)((_, _) => Task.FromResult<string?>(new string('C', 64)))); break;
                        case "epoch": LightingAuthorities[binding.SessionId].InvalidateHardware(); break;
                        case "pause": fixture.Provider.SetBackgroundWorkPaused(true); break;
                    }
                }));
                string path = Path.Combine(root, "lighting-detach.json");
                if (change == "pauseResumeDuringPublish")
                {
                    using var checkpoint = JsonDocument.Parse(await File.ReadAllTextAsync(path));
                    Assert.AreEqual("Prepared", checkpoint.RootElement.GetProperty("state").GetString());
                    Assert.IsNull(fixture.Cache, "Publish interruption must leave Gradient stopped");
                }
                else
                {
                    Assert.IsFalse(File.Exists(path), change + ": invalid authority must not prepare a checkpoint");
                    Assert.IsNotNull(fixture.Cache, change + ": denied authority must not steal Gradient ownership");
                }
                fixture.Provider.SetBackgroundWorkPaused(false);
                Assert.AreEqual(0, fixture.Bus.Writes, change);
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
    }

    private static async Task<KeyboardLightingPlan> JournalDetach(object journal, GradientFixture fixture, object binding, bool trusted = true,
        Action? beforeDispatch = null)
    {
        var bound = (LightingDetachBinding)binding;
        if (trusted)
        {
            var store = (AtomicJsonStore)journal.GetType().GetField("store", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(journal)!;
            string root = Path.GetDirectoryName(store.FilePath)!;
            string sessionPath = Path.Combine(root, "client-control-session.json");
            if (!File.Exists(sessionPath))
            {
                var session = new ClientControlSessionSnapshot(1, Guid.NewGuid(),
                    new(bound.SessionId, bound.HardwareEpoch, bound.DeviceKey, DateTimeOffset.UtcNow), bound.OwnerSid, 1, 1,
                    DateTime.UtcNow.AddSeconds(-1).ToFileTimeUtc(), bound.Identity, new(null, null, null, GradientFixture.Plan, false, null))
                    { Phase = ClientControlSessionPhase.Closing };
                await File.WriteAllTextAsync(sessionPath, JsonSerializer.Serialize(session, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
                await File.WriteAllBytesAsync(Path.Combine(root, "client-session-recovery.json"), LightingPlanBytes(bound.SessionId, bound.OperationId));
            }
            typeof(WindowsHomeHardwareProvider).GetField("identity", Private)!.SetValue(fixture.Provider, bound.Identity);
            typeof(WindowsHomeHardwareProvider).GetField("lightingDetachDeviceKeyReader", Private)!.SetValue(fixture.Provider,
                (Func<HardwareIdentity, CancellationToken, Task<string?>>)((_, _) => Task.FromResult<string?>(bound.DeviceKey)));
        }
        beforeDispatch?.Invoke();
        try
        {
            return await (Task<KeyboardLightingPlan>)journal.GetType().GetMethod(trusted ? "DetachBoundAsync" : "DetachAsync")!
                .Invoke(journal, trusted ? [fixture.Provider, binding, LightingAuthorities[bound.SessionId], CancellationToken.None] :
                    [fixture.Provider, binding, CancellationToken.None])!;
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        { ExceptionDispatchInfo.Capture(error.InnerException).Throw(); throw; }
    }
}
