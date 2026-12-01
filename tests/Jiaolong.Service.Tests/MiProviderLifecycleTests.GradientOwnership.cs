using System.Diagnostics;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Hardware.Abstractions.Compatibility;
using Jiaolong.Hardware.Mechrevo.Controls;
using Jiaolong.Hardware.Mechrevo.Wmi;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class MiProviderLifecycleTests
{
    [TestMethod]
    public void Gradient_snapshot_preserves_software_effect_only_while_physical_frame_matches()
    {
        using var fixture = new GradientFixture();
        Assert.AreEqual(GradientFixture.Plan with { LogoEnabled = true }, fixture.Read());
        fixture.Bus.Values[15] = [0];
        Assert.AreEqual(false, fixture.Read()!.LogoEnabled);
        fixture.Bus.Values[18] = [2];
        var actual = fixture.Read();
        Assert.AreEqual("Fixed", actual!.Effect);
        Assert.AreEqual(2, actual.BrightnessLevel);
        Assert.IsNull(fixture.Cache);
        Assert.AreEqual(0, fixture.Bus.Writes);
    }

    [TestMethod]
    public void Gradient_external_frame_mode_level_or_unreadable_state_stops_before_next_write()
    {
        foreach (string change in new[] { "color", "mode", "level", "unreadable" })
        {
            using var fixture = new GradientFixture();
            fixture.Change(change);
            fixture.Tick();
            Assert.AreEqual(0, fixture.Bus.Writes, change);
            Assert.IsNull(fixture.Cache, change);
            var actual = fixture.Read();
            if (change == "unreadable") Assert.IsNull(actual);
            else Assert.AreEqual("Fixed", actual!.Effect);
        }
        using var paused = new GradientFixture();
        paused.Provider.SetBackgroundWorkPaused(true);
        paused.Tick();
        Assert.AreEqual(0, paused.Bus.Reads);
        Assert.AreEqual(0, paused.Bus.Writes);
        Assert.IsNotNull(paused.Cache);
    }

    [TestMethod]
    public void Gradient_preview_expiry_and_dispose_preserve_unconfirmed_original_without_overwriting_external_state()
    {
        foreach (string change in new[] { "color", "unreadable" })
        {
            using var fixture = new GradientFixture();
            fixture.Lease.Begin(new("Fixed", 67) { BrightnessLevel = 2, Red = 1, Green = 2, Blue = 3 }, DateTimeOffset.UtcNow.AddMinutes(-1));
            fixture.Change(change);
            fixture.Tick();
            Assert.AreEqual(0, fixture.Bus.Writes, change);
            Assert.IsNotNull(fixture.Lease.Original);
            Assert.AreEqual(CommandState.Rejected, fixture.ApplyPreview().State,
                "A later preview cannot reuse an original snapshot whose ownership was lost.");
            fixture.Provider.Dispose();
            Assert.AreEqual(0, fixture.Bus.Writes, "Dispose cannot bypass lost preview ownership.");
            Assert.IsNotNull(fixture.Lease.Original);
        }
        foreach (string failure in new[] { "competing", "frameFailure", "rollbackFailed" })
        {
            using var fixture = new GradientFixture();
            fixture.Lease.Begin(new("Fixed", 67) { BrightnessLevel = 2, Red = 1, Green = 2, Blue = 3 }, DateTimeOffset.UtcNow);
            if (failure == "rollbackFailed")
            {
                fixture.Bus.FailWrites = true;
                Assert.AreEqual(CommandState.RecoveryRequired, fixture.ApplyPreview().State);
            }
            else
            {
                fixture.Competing = failure == "competing";
                fixture.Bus.FailWrites = failure == "frameFailure";
                typeof(WindowsHomeHardwareProvider).GetField("lightingFailures", Private)!.SetValue(fixture.Provider, 2);
                fixture.Tick();
            }
            int writes = fixture.Bus.Writes;
            fixture.Competing = fixture.Bus.FailWrites = false;
            Assert.AreEqual(CommandState.RecoveryRequired, fixture.RestorePreview().State, failure);
            fixture.Provider.Dispose();
            Assert.AreEqual(writes, fixture.Bus.Writes, "Terminal failure cannot authorize a stale preview restore: " + failure);
            Assert.IsNotNull(fixture.Lease.Original);
        }
        using var ordinary = new GradientFixture();
        ordinary.Lease.Begin(new("Fixed", 67) { BrightnessLevel = 2, Red = 1, Green = 2, Blue = 3 }, DateTimeOffset.UtcNow.AddMinutes(-1));
        ordinary.Tick();
        Assert.IsTrue(ordinary.Bus.Writes > 0);
        Assert.IsNull(ordinary.Lease.Original);
        Assert.AreEqual(2, ordinary.Read()!.BrightnessLevel);
    }

    [TestMethod]
    public async Task Gradient_detach_persists_actual_fixed_frame_and_retries_without_dynamic_writes()
    {
        using var fixture = new GradientFixture();
        KeyboardLightingPlan? durable = null;
        KeyboardLightingPlan? attempted = null;
        await Assert.ThrowsAsync<IOException>(() => Detach(fixture, null, frame =>
        {
            attempted = frame;
            fixture.Tick();
            throw new IOException("checkpointPublishFailed");
        }));
        Assert.IsNotNull(attempted);
        Assert.AreEqual("Fixed", attempted.Effect);
        Assert.AreEqual((byte)255, attempted.Red);
        Assert.AreEqual((byte)165, attempted.Green);
        Assert.AreEqual((byte)0, attempted.Blue);
        Assert.AreEqual(true, attempted.LogoEnabled);
        Assert.IsNull(durable, "A failed checkpoint callback cannot publish recovery proof");
        fixture.Tick();
        Assert.AreEqual(0, fixture.Bus.Writes, "Interrupted persistence must leave dynamic writes stopped");
        var stopped = await Detach(fixture, null, frame => { fixture.Tick(); durable = frame; });
        Assert.AreEqual(attempted, stopped);
        Assert.AreEqual(durable, fixture.Read(), "Readback must be the real Fixed frame, not virtual Gradient metadata");
        Assert.AreEqual(stopped, await Detach(fixture, durable, _ => Assert.Fail("Committed detach must not republish")));
        fixture.Tick();
        Assert.AreEqual(0, fixture.Bus.Writes);
    }

    [TestMethod]
    public async Task Gradient_detach_restart_validates_receipt_and_refuses_changed_or_unreadable_frames_without_writes()
    {
        KeyboardLightingPlan? receipt = null;
        using (var original = new GradientFixture())
            await Detach(original, null, frame => receipt = frame);
        Assert.IsNotNull(receipt);
        foreach (string change in new[] { "none", "color", "mode", "level", "logo", "unreadable" })
        {
            using var restarted = new GradientFixture();
            typeof(WindowsHomeHardwareProvider).GetField("appliedLighting", Private)!.SetValue(restarted.Provider, null);
            typeof(WindowsHomeHardwareProvider).GetField("lightingController", Private)!.SetValue(restarted.Provider, null);
            await Assert.ThrowsAsync<IOException>(() => Detach(restarted, null, _ => Assert.Fail("Restart cannot invent a missing receipt")));
            restarted.Change(change);
            if (change == "none")
                Assert.AreEqual(receipt, await Detach(restarted, receipt, _ => Assert.Fail("Receipt already durable")));
            else await Assert.ThrowsAsync<IOException>(() => Detach(restarted, receipt, _ => Assert.Fail("Changed frame cannot publish")));
            restarted.Tick();
            Assert.AreEqual(0, restarted.Bus.Writes, change);
        }
    }

    [TestMethod]
    public async Task Gradient_detach_callback_cannot_reenter_lighting_writes_or_restart_dynamic_timer()
    {
        using var fixture = new GradientFixture();
        await Assert.ThrowsAsync<IOException>(() => Detach(fixture, null, _ =>
        {
            Assert.AreNotEqual(CommandState.Applied, fixture.ApplyPreview().State,
                "Checkpoint callback must not reenter provider lighting mutation");
            throw new IOException("publishLost");
        }));
        fixture.Tick();
        Assert.IsNull(fixture.Cache);
        Assert.AreEqual(0, fixture.Bus.Writes);
    }

    [TestMethod]
    public async Task Gradient_detach_reentrant_public_command_rejects_before_contended_command_gate()
    {
        using var fixture = new GradientFixture();
        using var publishEntered = new ManualResetEventSlim();
        using var commandHeld = new ManualResetEventSlim();
        using var releaseContender = new ManualResetEventSlim();
        var type = typeof(WindowsHomeHardwareProvider);
        object commandGate = type.GetField("commandGate", Private)!.GetValue(fixture.Provider)!;
        object providerGate = type.GetField("gate", Private)!.GetValue(fixture.Provider)!;
        var contender = Task.Run(() =>
        {
            if (!publishEntered.Wait(TimeSpan.FromSeconds(3))) throw new TimeoutException("Detach never entered publish");
            lock (commandGate)
            {
                commandHeld.Set();
                // Model a queued command's commandGate -> gate order, with an explicit test cleanup escape.
                while (!releaseContender.IsSet)
                {
                    if (!Monitor.TryEnter(providerGate, 10)) continue;
                    Monitor.Exit(providerGate);
                    return;
                }
            }
        });
        var detach = Task.Run(() => Detach(fixture, null, _ =>
        {
            publishEntered.Set();
            if (!commandHeld.Wait(TimeSpan.FromSeconds(3))) throw new TimeoutException("Contender did not hold commandGate");
            var result = fixture.Provider.ExecuteAsync(new SetKeyboardLightingCommand(Guid.NewGuid(), GradientFixture.Plan),
                CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreNotEqual(CommandState.Applied, result.State);
        }));
        bool finishedWithoutBreakingContention;
        try { finishedWithoutBreakingContention = await Task.WhenAny(detach, Task.Delay(500)) == detach; }
        finally
        {
            releaseContender.Set();
            await Task.WhenAll(detach, contender).WaitAsync(TimeSpan.FromSeconds(5));
        }
        Assert.IsTrue(finishedWithoutBreakingContention,
            "Public command waited for commandGate while detach held gate; a real queued command would deadlock");
        Assert.AreEqual(0, fixture.Bus.Writes);
    }

    [TestMethod]
    public async Task Gradient_detach_persistence_callback_never_holds_provider_gate_across_async_work()
    {
        using var fixture = new GradientFixture();
        object providerGate = typeof(WindowsHomeHardwareProvider).GetField("gate", Private)!.GetValue(fixture.Provider)!;
        Task? worker = null;
        bool acquiredWhilePublishing = false;
        try
        {
            await Detach(fixture, null, _ =>
            {
                worker = Task.Run(() => { lock (providerGate) { } });
                acquiredWhilePublishing = worker.Wait(TimeSpan.FromMilliseconds(500));
            });
        }
        finally { if (worker is not null) await worker.WaitAsync(TimeSpan.FromSeconds(3)); }
        Assert.IsTrue(acquiredWhilePublishing,
            "An asynchronous persistence callback requiring provider gate must not deadlock detach");
        fixture.Tick();
        Assert.IsNull(fixture.Cache);
        Assert.AreEqual(0, fixture.Bus.Writes);
    }

    private static async Task<KeyboardLightingPlan> Detach(GradientFixture fixture, KeyboardLightingPlan? receipt,
        Action<KeyboardLightingPlan> persist)
    {
        var method = typeof(WindowsHomeHardwareProvider).GetMethod("DetachClientLightingDynamicsAsync");
        Assert.IsNotNull(method, "Provider must return and checkpoint the physical stopped frame");
        try
        {
            return await (Task<KeyboardLightingPlan>)method.Invoke(fixture.Provider,
                [GradientFixture.Plan, receipt, persist, CancellationToken.None])!;
        }
        catch (System.Reflection.TargetInvocationException error) when (error.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw();
            throw;
        }
    }

    private sealed class GradientFixture : IDisposable
    {
        public static readonly KeyboardLightingPlan Plan = new("Gradient", 100)
        { BrightnessLevel = 3, Red = 255, Green = 165, Blue = 0, Speed = 1.5 };
        public readonly WindowsHomeHardwareProvider Provider;
        public readonly GradientBus Bus = new();
        public bool Competing;
        private static readonly Type Type = typeof(WindowsHomeHardwareProvider);
        public KeyboardLightingPlan? Cache => (KeyboardLightingPlan?)Type.GetField("appliedLighting", Private)!.GetValue(Provider);
        public LightingPreviewLease Lease => (LightingPreviewLease)Type.GetField("lightingPreview", Private)!.GetValue(Provider)!;
        public GradientFixture()
        {
            Provider = new(() => Competing);
            var client = new MiCommonInterfaceClient(Bus, Bus);
            var decision = new CompatibilityDecision(CompatibilityMode.Writable,
                new CapabilitySnapshot([new("keyboardLighting", CapabilityState.Available, null),
                    new("quickSetting:lidLogo", CapabilityState.Available, null)]),
                new CompatibilityManifest { ManifestId = "fake", WmiProvider = new()
                { Namespace = "root\\WMI", Class = "MICommonInterface", InstanceName = "fake", ReadType = 250, WriteType = 251 } }, []);
            Set("miInterface", client); Set("compatibilityDecision", decision);
            Set("lightingController", new MiKeyboardLightingController(client, decision));
            Set("appliedLighting", Plan); Set("lastLightingColor", Plan.ColorAt(0));
            Set("observedMiProvider", decision.Manifest!.WmiProvider);
            var clock = (Stopwatch)Type.GetField("lightingClock", Private)!.GetValue(Provider)!;
            clock.Start();
            Assert.IsTrue(SpinWait.SpinUntil(() => clock.ElapsedMilliseconds >= 25, 1000));
        }
        private void Set(string field, object? value) => Type.GetField(field, Private)!.SetValue(Provider, value);
        public KeyboardLightingPlan? Read() => (KeyboardLightingPlan?)Type.GetMethod("ReadLightingLocked", Private)!.Invoke(Provider, [CancellationToken.None]);
        public void Tick() => Type.GetMethod("OnLightingFrame", Private)!.Invoke(Provider, [null]);
        public CommandResult ApplyPreview() => (CommandResult)Type.GetMethod("ExecuteLightingLocked", Private)!
            .Invoke(Provider, [new SetKeyboardLightingCommand(Guid.NewGuid(), Plan) { Preview = true }, CancellationToken.None])!;
        public CommandResult RestorePreview() => (CommandResult)Type.GetMethod("RestoreLightingPreviewLocked", Private)!
            .Invoke(Provider, [Guid.NewGuid(), CancellationToken.None])!;
        public void Change(string change)
        {
            if (change == "color") Bus.Values[17] = [0, 0, 255];
            if (change == "mode") Bus.Values[16] = [0];
            if (change == "level") Bus.Values[18] = [2];
            if (change == "logo") Bus.Values[15] = [0];
            if (change == "unreadable") Bus.Unavailable = true;
        }
        public void Dispose() { Provider.Dispose(); Lease.Complete(); }
    }

    private sealed class GradientBus : IMiReadTransport, IMiWriteTransport
    {
        public readonly Dictionary<byte, byte[]> Values = new() { [15] = [1], [16] = [2], [17] = [255, 165, 0], [18] = [3] };
        public int Reads, Writes;
        public bool Unavailable, FailWrites;
        public Action? BeforeRead;
        public Task<byte[]?> ReadAsync(MiReadBinding binding, CancellationToken token)
        {
            Reads++;
            BeforeRead?.Invoke();
            byte[] result = new byte[32]; Values[binding.MethodName].CopyTo(result, 4);
            return Task.FromResult<byte[]?>(Unavailable ? null : result);
        }
        public Task<byte[]?> WriteAsync(VerifiedWmiBinding binding, ReadOnlyMemory<byte> request, CancellationToken token)
        {
            Writes++; Values[binding.MethodName] = request.Slice(4, binding.MethodName == 17 ? 3 : 1).ToArray();
            return Task.FromResult<byte[]?>(FailWrites ? null : []);
        }
    }
}
