using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Restricted_oc_confirmed_exit_completes_without_touching_oc_evidence(bool keep)
    {
        using var fixture = new Fixture();
        var (handle, record) = await PrepareRestrictedConfirmation(fixture);
        var preview = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), keep), handle)).RestrictedOcExitPreview!;
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(
            Guid.NewGuid(), preview.ChallengeId, keep, true), handle)).State);
        byte[] original = await File.ReadAllBytesAsync(record);
        int writes = fixture.Provider.WriteCount;
        var originalCurves = fixture.Provider.Cpu.PerCoreCurveOptimizer!.ToDictionary(pair => pair.Key, pair => pair.Value);
        var originalGpuOffsets = fixture.Provider.Gpu.Nodes.Select(node => node.OffsetKhz).ToArray();
        fixture.Provider.RejectCpuWrites = true;
        fixture.Provider.RejectCpuRestores = true;
        var dispatched = new List<HardwareCommand>();
        fixture.Provider.BeforeWrite = command => { dispatched.Add(command); return Task.CompletedTask; };
        var result = await fixture.Runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId,
            fixture.Owner, CancellationToken.None, keepChanges: keep);
        Assert.AreEqual(CommandState.Applied, result.State);
        Assert.AreEqual("CpuOcUnverifiedRetained", result.RestorationStatus);
        Assert.AreEqual(ClientControlSessionPhase.Completed,
            (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);
        // The fixture begins with a nonzero VF point; normal exit resets it independently of OC.
        Assert.AreEqual(writes + (keep ? 0 : 1), fixture.Provider.WriteCount);
        Assert.AreEqual(keep ? 0 : 1, dispatched.Count);
        if (!keep)
        {
            Assert.IsInstanceOfType<SetGpuVfCurveCommand>(dispatched.Single());
            var vf = (SetGpuVfCurveCommand)dispatched.Single();
            CollectionAssert.AreEqual(originalGpuOffsets, vf.ExpectedOffsetsKhz);
            CollectionAssert.AreEqual(new int[127], vf.OffsetsKhz);
        }
        CollectionAssert.AreEqual(keep ? originalGpuOffsets : new int[127],
            fixture.Provider.Gpu.Nodes.Select(node => node.OffsetKhz).ToArray());
        CollectionAssert.AreEquivalent(originalCurves.ToArray(), fixture.Provider.Cpu.PerCoreCurveOptimizer!.ToArray());
        CollectionAssert.AreEqual(original, await File.ReadAllBytesAsync(record));
        var reopened = await fixture.Begin(null);
        Assert.AreNotEqual(handle.SessionId, reopened.SessionId);
        Assert.AreEqual("CpuOcUnverifiedRetained",
            (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.PreviousRestorationStatus);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Restricted_oc_exit_restores_independent_lighting_and_preserves_conflicting_curve_ownership(bool keep)
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        var originalLight = fixture.Provider.Light;
        var changedLight = originalLight with { Red = 1 };
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetKeyboardLightingCommand(Guid.NewGuid(),
            changedLight), handle)).State);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetCpuTuningCommand(Guid.NewGuid(), CpuPlan(null, -5), true), handle)).State);
        var session = (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!;
        await SeedOcEvidence(fixture, session);
        string record = Directory.GetFiles(Path.Combine(fixture.Root, CpuOcOwnershipGuard.DirectoryName), "*.json").Single();
        await File.WriteAllTextAsync(record, (await File.ReadAllTextAsync(record)).Replace("SubmittedUnverified", "Unknown", StringComparison.Ordinal));
        var preview = (await fixture.Write(new InspectRestrictedOcExitCommand(Guid.NewGuid(), keep), handle)).RestrictedOcExitPreview!;
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new ConfirmRestrictedOcExitCommand(
            Guid.NewGuid(), preview.ChallengeId, keep, true), handle)).State);
        var result = await fixture.Runtime.EndClientControlSessionAsync(Guid.NewGuid(), handle.SessionId,
            fixture.Owner, CancellationToken.None, keepChanges: keep);
        Assert.AreEqual(CommandState.RecoveryRequired, result.State);
        var saved = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.IsTrue(saved.Current!.Fields.ContainsKey("performance.negativeCurveOptimizer"));
        Assert.IsTrue(saved.Current.Fields.Keys.Any(key => key.StartsWith("lighting.", StringComparison.Ordinal)));
        Assert.AreEqual(keep ? changedLight : originalLight, fixture.Provider.Light);
        Assert.IsTrue(fixture.Provider.Cpu.PerCoreCurveOptimizer!.Values.All(value => value == -5));
        Assert.AreNotEqual(ClientControlSessionPhase.Completed,
            (await new ClientControlSessionStore(fixture.Root).ReadAsync(CancellationToken.None))!.Phase);
    }
}
