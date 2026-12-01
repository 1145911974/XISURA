using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

public sealed partial class HomeControlSessionTests
{
    internal static async Task AssertRecoveryOfferValidationAsync()
    {
        foreach (int response in new[] { 0, 1, 2, 3, 4 })
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            string name = "Xisura-recovery-offer-" + Guid.NewGuid().ToString("N");
            await using var server = new ReconnectServer(name, CreateState(PerformanceMode.Turbo));
            server.RecoveryOfferResultFactory = result => response switch
            {
                1 => result with { State = CommandState.Rejected },
                2 => result with { SubmissionStatus = "RecoveryAttachmentReadOnly" },
                3 => result with { ClientSession = null },
                4 => result with { ClientSession = server.Handle with { SessionId = Guid.Empty, DeviceKey = "invalid" } },
                _ => result
            };
            using var paths = new ManagedSessionTestPaths();
            await using var session = new HomeControlSession(new ControlCenterClient(name), new RecoveryNoWriteRadio(),
                new AppliedConfigurationRestore(paths), new DeviceSchedulingBaselineStore(paths), manageClientSession: true);
            if (response == 0) Assert.AreEqual(server.Handle, await session.GetRecoveryOfferAsync(deadline.Token));
            else await Assert.ThrowsAsync<InvalidOperationException>(() => session.GetRecoveryOfferAsync(deadline.Token));
            Assert.IsFalse(session.IsRecoveryOnly, "Offer inspection must not attach or grant control authority");
            Assert.HasCount(0, server.SessionOperations);
            Assert.HasCount(0, server.Commands);
            Assert.HasCount(1, server.RecoveryRequests);
            Assert.AreEqual("getClientSessionRecoveryOffer", server.RecoveryRequests[0].Operation);
            Assert.HasCount(0, server.RecoveryRequests[0].Payload.EnumerateObject().ToArray());
        }
    }

    internal static async Task AssertExplicitRecoveryReadOnlyAsync()
    {
        foreach (bool refused in new[] { false, true })
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            string name = "Xisura-explicit-recovery-" + Guid.NewGuid().ToString("N");
            await using var server = new ReconnectServer(name, CreateState(PerformanceMode.Turbo)) { RefuseRecoveryAttachment = refused };
            using var paths = new ManagedSessionTestPaths();
            var client = new ControlCenterClient(name);
            await using var session = new HomeControlSession(client, new RecoveryNoWriteRadio(),
                new AppliedConfigurationRestore(paths), new DeviceSchedulingBaselineStore(paths), manageClientSession: true);
            if (refused)
                await Assert.ThrowsAsync<InvalidOperationException>(() => session.AttachRecoverySessionAsync(server.Handle.SessionId, deadline.Token));
            else
                await session.AttachRecoverySessionAsync(server.Handle.SessionId, deadline.Token);
            await session.StartAsync(deadline.Token);
            Assert.AreEqual(HomeSessionStatus.ReadOnly, session.Status);
            foreach (var command in new HardwareCommand[] { new SetLidLogoCommand(Guid.NewGuid(), true),
                         new SetQuickSettingCommand(Guid.NewGuid(), QuickSettingKind.Wifi, false) })
            {
                var result = await session.ExecuteAsync(command, deadline.Token);
                Assert.AreEqual(CommandState.Rejected, result.State);
                Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
            }
            Assert.AreEqual(CommandState.Rejected, (await session.SendAdaptiveContextAsync(
                new(DateTimeOffset.UtcNow, null, 0, false), deadline.Token)).State);
            Assert.AreEqual(CommandState.Rejected, (await session.PublishPresetsAsync([], [], 0, deadline.Token)).State);
            Assert.HasCount(0, server.Commands);
            CollectionAssert.AreEqual(new[] { "attachClientSessionRecovery" }, server.SessionOperations);
            Assert.AreEqual(server.Handle.SessionId, server.RecoveryRequests[0].Payload.GetProperty("sessionId").GetGuid());
            if (!refused)
            {
                Assert.AreEqual(CommandState.Applied, (await session.ContinueRecoverySessionAsync(deadline.Token)).State);
                Assert.AreEqual(server.RecoveryAttachmentId, server.RecoveryRequests[1].Payload.GetProperty("attachmentId").GetGuid());
                Assert.HasCount(1, server.RecoveryRequests[1].Payload.EnumerateObject().ToArray());
                var generation = typeof(ControlCenterClient).GetField("connectionGeneration",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                generation.SetValue(client, (long)generation.GetValue(client)! + 1);
                await Assert.ThrowsAsync<InvalidOperationException>(() => session.ContinueRecoverySessionAsync(deadline.Token));
                Assert.HasCount(2, server.RecoveryRequests);
                await session.AttachRecoverySessionAsync(server.Handle.SessionId, deadline.Token);
                Assert.HasCount(3, server.RecoveryRequests);
                Assert.AreEqual("attachClientSessionRecovery", server.RecoveryRequests[2].Operation);
                Assert.AreEqual(CommandState.Applied, (await session.ContinueRecoverySessionAsync(deadline.Token)).State);
                Assert.HasCount(4, server.RecoveryRequests);
                await Assert.ThrowsAsync<InvalidOperationException>(() => session.EndControlSessionAsync(deadline.Token));
                Assert.IsFalse(server.SessionOperations.Contains("endClientSession"),
                    "Recovery-only session must not submit End using the original process authorization");
            }
            else
                await Assert.ThrowsAsync<InvalidOperationException>(() => session.ContinueRecoverySessionAsync(deadline.Token));
        }
    }

    internal static async Task AssertQueuedRadioCannotWriteAfterRecoveryRequestedAsync()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        string name = "Xisura-recovery-radio-race-" + Guid.NewGuid().ToString("N");
        await using var server = new ReconnectServer(name, CreateState(PerformanceMode.Turbo));
        using var paths = new ManagedSessionTestPaths();
        var radio = new RecoveryNoWriteRadio();
        await using var session = new HomeControlSession(new ControlCenterClient(name), radio,
            new AppliedConfigurationRestore(paths), new DeviceSchedulingBaselineStore(paths), manageClientSession: true);
        var gate = (SemaphoreSlim)typeof(HomeControlSession).GetField("controlStateGate",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
        await gate.WaitAsync(deadline.Token);
        Task<CommandResult> pendingRadio;
        Task pendingAttach;
        try
        {
            pendingRadio = session.ExecuteAsync(new SetQuickSettingCommand(Guid.NewGuid(), QuickSettingKind.Wifi, false), deadline.Token);
            pendingAttach = session.AttachRecoverySessionAsync(server.Handle.SessionId, deadline.Token);
        }
        finally { gate.Release(); }
        var result = await pendingRadio;
        await pendingAttach;
        Assert.AreEqual(0, radio.Writes, "A radio command queued before Attach must recheck recovery mode under the gate");
        Assert.AreEqual(CommandState.Rejected, result.State);
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
    }

    private sealed class RecoveryNoWriteRadio : IInteractiveRadioController
    {
        public int Writes { get; private set; }
        public Task<HomeRadioSnapshot> ReadAsync(CancellationToken token) => Task.FromResult(new HomeRadioSnapshot(true, false, null));
        public Task<bool> SetAsync(QuickSettingKind setting, bool enabled, CancellationToken token)
        {
            Writes++;
            throw new AssertFailedException("Recovery mode must not write local radio state");
        }
    }
}
