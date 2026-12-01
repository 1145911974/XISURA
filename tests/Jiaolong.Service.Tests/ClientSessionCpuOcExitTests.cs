using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Oc_evidence_retains_unowned_curve_without_claiming_restore_and_survives_reopen()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        fixture.Provider.SetExternalCurve(-12);
        int writes = fixture.Provider.WriteCount;
        var exitCommands = new List<HardwareCommand>();
        fixture.Provider.BeforeWrite = command => { exitCommands.Add(command); return Task.CompletedTask; };
        var result = await fixture.End(handle);
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.AreEqual("CpuOcUnverifiedRetained", result.RestorationStatus);
        // The fixture starts with one non-zero V/F offset; normal exit clears it independently of OC.
        Assert.AreEqual(writes + 1, fixture.Provider.WriteCount);
        Assert.AreEqual(1, exitCommands.Count);
        Assert.IsInstanceOfType<SetGpuVfCurveCommand>(exitCommands[0]);
        Assert.IsTrue(fixture.Provider.Offsets().All(value => value == 0));
        Assert.IsTrue(fixture.Provider.Cpu.PerCoreCurveOptimizer!.Values.All(value => value == -12));
        using var plan = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(fixture.Root, "client-session-recovery.json")));
        Assert.IsFalse(plan.RootElement.GetProperty("steps").EnumerateArray().Any(step => step.GetProperty("key").GetString() == "performance.negativeCurveOptimizer"));
        Assert.AreEqual(64, plan.RootElement.GetProperty("cpuOcRetainedEvidenceSha256").GetString()!.Length);
        var next = await fixture.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(),
            fixture.Owner with { ProcessId = 43, ProcessCreationFileTimeUtc = fixture.Owner.ProcessCreationFileTimeUtc + 1 }, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, next.State);
        Assert.AreEqual(writes + 1, fixture.Provider.WriteCount);
        Assert.AreEqual(1, exitCommands.Count, "Reopen must not dispatch another command.");
    }

    [TestMethod]
    public async Task Oc_evidence_refuses_owned_curve_without_writing()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        await fixture.Write(new SetCpuTuningCommand(Guid.NewGuid(), CpuPlan(null, -5), true), handle);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        int writes = fixture.Provider.WriteCount;
        var result = await fixture.End(handle);
        Assert.AreEqual(CommandState.RecoveryRequired, result.State);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.IsTrue(fixture.Provider.Cpu.PerCoreCurveOptimizer!.Values.All(value => value == -5));
    }

    [TestMethod]
    public async Task Earlier_session_oc_evidence_skips_new_session_co_exit_default_without_writing()
    {
        using var fixture = new Fixture();
        var first = await fixture.Begin(null);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        Assert.AreEqual(CommandState.Applied, (await fixture.End(first)).State);
        var second = await fixture.Begin(-30);
        fixture.Provider.SetExternalCurve(-12);
        int writes = fixture.Provider.WriteCount;
        var result = await fixture.End(second);
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.AreEqual("CpuOcExitDefaultSkipped", result.RestorationStatus);
        Assert.AreEqual(writes, fixture.Provider.WriteCount);
        Assert.IsTrue(fixture.Provider.Cpu.PerCoreCurveOptimizer!.Values.All(value => value == -12));
        using var plan = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(fixture.Root, "client-session-recovery.json")));
        Assert.IsTrue(plan.RootElement.GetProperty("cpuOcSkippedExitDefault").GetBoolean());
        Assert.IsFalse(plan.RootElement.GetProperty("steps").EnumerateArray().Any(step => step.GetProperty("key").GetString() == "performance.negativeCurveOptimizer"));
    }

    private static async Task SeedOcEvidence(Fixture fixture, ClientControlSessionSnapshot session)
    {
        var pending = new CpuOcSubmissionEvidence(Guid.NewGuid(), session.ServiceSessionId, session.Handle.SessionId,
            session.Handle.HardwareEpoch, CpuOcSubmissionKind.Enabled, 1, "Pending")
            { OwnerSid = session.OwnerSid, Identity = session.Identity };
        var result = await CpuOcOwnershipGuard.SubmitAsync(fixture.Root, pending,
            () => Task.FromResult(new CommandResult(pending.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.Changed }), CancellationToken.None);
        Assert.AreEqual("SubmittedUnverified", result.SubmissionStatus);
    }
}
