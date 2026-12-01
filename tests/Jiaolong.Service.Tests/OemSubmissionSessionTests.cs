using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Smu_unknown_blocks_new_cpu_operations_without_blocking_exit_recovery()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetCpuTuningCommand(Guid.NewGuid(), CpuPlan(4600, -5), true), handle)).State);
        var pending = new CpuSmuSubmission(Guid.NewGuid(), new("MRID6-23", "V35", "cpu", "gpu"),
            fixture.Owner.UserSid, fixture.Runtime.SessionId, handle.SessionId, 1, CpuSmuLimitField.SlowPptMilliwatts, 55000, DateTimeOffset.UtcNow);
        await HomeServiceRuntime.SubmitSmuWithAuditAsync(fixture.Root, pending, () => throw new IOException("reply lost"), CancellationToken.None);
        int writes = fixture.Provider.WriteCount;
        var result = await fixture.Write(new SetCpuTuningCommand(Guid.NewGuid(), new(null, null, null, 3000, null, null, null, null), true), handle);
        Assert.AreEqual(CommandState.RecoveryRequired, result.State);
        Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.AreEqual(CommandState.Applied, (await fixture.Runtime.EndClientControlSessionAsync(Guid.NewGuid(),
            handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        Assert.AreEqual(OriginalFrequency, fixture.Provider.Cpu.AcFrequency());
        Assert.AreEqual(OriginalCurve, fixture.Provider.Cpu.NegativeCurveOptimizer);
    }

    [TestMethod]
    public async Task Oem_unknown_blocks_cpu_mode_and_preset_writes_but_not_exit_recovery()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetCpuTuningCommand(Guid.NewGuid(), CpuPlan(4600, -5), true), handle)).State);
        var pending = new CpuOemSubmission(Guid.NewGuid(), new("other-board", "changed-bios", "cpu", "gpu"),
            fixture.Owner.UserSid, fixture.Runtime.SessionId, handle.SessionId, 1, CpuOemLimitField.SplWatts, 55, DateTimeOffset.UtcNow);
        await HomeServiceRuntime.SubmitOemWithAuditAsync(fixture.Root, pending, () => throw new IOException("reply lost"), CancellationToken.None);
        int writes = fixture.Provider.WriteCount;
        var id = Guid.NewGuid();
        HardwareCommand[] commands = [new SetCpuTuningCommand(Guid.NewGuid(), new(null, null, null, 3000, null, null, null, null), true),
            new SetPerformanceModeCommand(Guid.NewGuid(), PerformanceMode.Turbo),
            new ApplyControlRequestCommand(id, new(id, 0, ControlOrigin.PresetUse, ControlModeId.Turbo, PerformanceMode.Turbo, []))];
        foreach (var command in commands)
        {
            var result = await fixture.Write(command, handle);
            Assert.AreEqual(CommandState.RecoveryRequired, result.State, command.GetType().Name);
            Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
        }
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.AreEqual(CommandState.Applied, (await fixture.Runtime.EndClientControlSessionAsync(Guid.NewGuid(),
            handle.SessionId, fixture.Owner, CancellationToken.None)).State);
        Assert.AreEqual(OriginalFrequency, fixture.Provider.Cpu.AcFrequency());
        Assert.AreEqual(OriginalCurve, fixture.Provider.Cpu.NegativeCurveOptimizer);
    }

    [TestMethod]
    public async Task Oem_submission_requires_real_active_session_and_retains_audit_after_exit()
    {
        using var fixture = new Fixture();
        var provider = new OemSubmissionProvider(fixture.Provider, fixture.Root);
        var runtime = new HomeServiceRuntime(provider, journal: fixture.Journal, requireClientSessions: true);
        await runtime.InitializeAsync(CancellationToken.None);
        SubmitCpuOemLimitCommand Request(Guid? session) => new(Guid.NewGuid(), CpuOemLimitField.SplWatts, 55, true)
            { ClientSessionId = session };
        Assert.AreEqual(CommandState.Rejected, (await runtime.ExecuteAsync(Request(null), CancellationToken.None)).State);
        var begun = await runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, begun.State);
        var handle = begun.ClientSession!;
        Assert.AreEqual(CommandState.Applied, (await runtime.ConfigureClientSessionExitAsync(Guid.NewGuid(),
            new(handle.SessionId, null), fixture.Owner, CancellationToken.None)).State);
        var request = Request(handle.SessionId);
        Assert.AreEqual(CommandState.Rejected, (await runtime.ExecuteAsync(request, CancellationToken.None,
            fixture.Owner.ConnectionId, fixture.Owner.UserSid)).State);
        var result = await runtime.ExecuteAsync(request, CancellationToken.None, fixture.Owner.ConnectionId,
            fixture.Owner.UserSid, fixture.Owner);
        Assert.AreEqual(CommandState.Applied, result.State, result.Error?.Code.ToString());
        Assert.AreEqual("SubmittedUnverified", result.SubmissionStatus);
        Assert.AreEqual("Unavailable", result.RestorationStatus);
        var saved = await new AtomicJsonStore(Path.Combine(fixture.Root, "cpu-oem-submissions"), request.OperationId.ToString("N") + ".json")
            .ReadAsync<CpuOemSubmission>(CancellationToken.None);
        Assert.AreEqual(handle.SessionId, saved!.ClientSessionId);
        Assert.AreEqual(fixture.Owner.UserSid, saved.OwnerSid);
        Assert.AreEqual(1, provider.Writes);
        var journal = await fixture.Journal.ReadAsync(CancellationToken.None);
        Assert.IsFalse(journal.Current!.Fields.Keys.Any(key => key is "performance.splWatts"));
        await runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId, fixture.Owner, CancellationToken.None);
        Assert.AreEqual(1, provider.Writes, "Exit must not invent an OEM baseline or inverse write.");
        Assert.IsTrue(File.Exists(Path.Combine(fixture.Root, "cpu-oem-submissions", request.OperationId.ToString("N") + ".json")));
        Assert.AreNotEqual(CommandState.Applied, (await runtime.ExecuteAsync(Request(handle.SessionId), CancellationToken.None,
            fixture.Owner.ConnectionId, fixture.Owner.UserSid, fixture.Owner)).State);
    }

    private sealed class OemSubmissionProvider(Provider inner, string root) : IHomeHardwareProvider
    {
        public int Writes { get; private set; }
        public async Task<HomeHardwareState> DiagnoseAsync(CancellationToken token)
        {
            var state = await inner.DiagnoseAsync(token);
            return state with { Capabilities = state.Capabilities with
                { Items = [.. state.Capabilities.Items, new("cpuTuning", CapabilityState.Available, null)] } };
        }
        public Task<HomeHardwareState> ReinitializeAsync(CancellationToken token) => DiagnoseAsync(token);
        public Task<HardwareSnapshot> ReadTelemetryAsync(CancellationToken token) => inner.ReadTelemetryAsync(token);
        public Task<HomeControlState> ReadControlsAsync(CancellationToken token) => inner.ReadControlsAsync(token);
        public Task<HomeControlState> ReadControlBaselineAsync(CancellationToken token, bool includeCpuAdvanced = false) => inner.ReadControlBaselineAsync(token, includeCpuAdvanced);
        public Task<string?> ReadDeviceRecoveryKeyAsync(HardwareIdentity identity, CancellationToken token) => inner.ReadDeviceRecoveryKeyAsync(identity, token);
        public async Task<CommandResult> ExecuteAsync(HardwareCommand command, CancellationToken token)
        {
            if (command is not SubmitCpuOemLimitCommand oem) return await inner.ExecuteAsync(command, token);
            var pending = await new AtomicJsonStore(Path.Combine(root, "cpu-oem-submissions"), oem.OperationId.ToString("N") + ".json")
                .ReadAsync<CpuOemSubmission>(token);
            Assert.AreEqual("Pending", pending!.Status);
            Writes++;
            return new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.Changed };
        }
    }
}
