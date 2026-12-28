using System.Reflection;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Prototype.Controls;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class FanReadbackDraftTests
{
    [TestMethod]
    public void Fan_editor_projection_applies_the_ceiling_only_to_auto_without_destroying_its_draft()
    {
        var method = typeof(FanWorkspaceV2).GetMethod("CaptureFanDraft", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(method);
        var reference = new FanCurveDraft(1);
        var draft = new FanCurveState(1, false, reference.Cpu.ToArray(), reference.Gpu.ToArray(), reference.Shared.ToArray());
        int? retainedCeiling = 2400;
        foreach (string strategy in new[] { "Auto", "Curve", "Fixed", "Auto" })
        {
            var captured = (FanCurveState)method.Invoke(null, [draft, strategy, 5000, retainedCeiling])!;
            Assert.AreEqual(strategy, captured.Strategy);
            Assert.AreEqual(strategy == "Auto" ? retainedCeiling : null, captured.MaximumRpm);
            Assert.AreEqual(5000, captured.FixedRpm);
            Assert.AreEqual(2400, retainedCeiling, "Switching strategies must not discard the Auto editor target.");
            Assert.IsTrue(captured.IsValid());
        }
        Assert.IsNull(((FanCurveState)method.Invoke(null, [draft, "Auto", 5000, null])!).MaximumRpm);
        string code = File.ReadAllText(Path.Combine(TestSourceRoot.Path, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", "FanWorkspaceV2.xaml.cs"));
        StringAssert.Contains(code, "CaptureDraft() => CaptureFanDraft(");
        StringAssert.Contains(code, "MaximumRpmToggle.IsOn ? (int)MaximumRpmTarget.Value : null");
    }

    [TestMethod]
    public void Noncurve_empty_readback_has_editable_reference_curves_and_preserves_real_targets()
    {
        var canEdit = typeof(FanWorkspaceV2).GetMethod("CanEditFanDraft", BindingFlags.Static | BindingFlags.NonPublic)!;
        foreach (var status in new Jiaolong_ControlCenter.Services.HomeSessionStatus?[]
                 { null, Jiaolong_ControlCenter.Services.HomeSessionStatus.Disconnected, Jiaolong_ControlCenter.Services.HomeSessionStatus.ReadOnly,
                     Jiaolong_ControlCenter.Services.HomeSessionStatus.Connected })
        {
            Assert.IsTrue((bool)canEdit.Invoke(null, [status, null, true])!, "Offline preset drafts must remain editable");
            Assert.IsFalse((bool)canEdit.Invoke(null, [status, null, false])!, "Live hardware controls must remain gated");
        }
        foreach (string strategy in new[] { "Fixed", "Auto" })
        foreach (int profile in new[] { 0, 1, 2 })
        {
            var plan = new FanControlPlan([]) { Strategy = strategy, FixedRpm = 3200, MaximumRpm = 4500 };
            var state = Project(plan, profile);
            Assert.IsTrue(state.IsValid());
            Assert.AreEqual(strategy, state.Strategy);
            Assert.AreEqual(3200, state.FixedRpm);
            Assert.AreEqual(4500, state.MaximumRpm);
            CollectionAssert.AreEqual(new FanCurveDraft(profile).Cpu.ToArray(), state.Cpu);
            Assert.AreEqual(0, plan.Points.Length, "Reference curves must not mutate the running plan");
        }
        var curve = new FanControlPlan([new(40, 30), new(90, 100)])
            { GpuPoints = [new(40, 40), new(90, 100)] };
        var actual = Project(curve, 1);
        Assert.IsTrue(actual.IsValid());
        Assert.IsFalse(actual.IsShared);
        CollectionAssert.AreEqual(new[] { new CurvePoint(40, 30), new CurvePoint(90, 100) }, actual.Cpu);
        CollectionAssert.AreEqual(new[] { new CurvePoint(40, 40), new CurvePoint(90, 100) }, actual.Gpu);
        Assert.IsFalse(Project(new FanControlPlan([]), 1).IsValid(), "Invalid real curves must not become recommendations");
        Assert.IsFalse(Project(new FanControlPlan([new(40, 50)]) { Strategy = "Fixed", FixedRpm = 3200 }, 1).IsValid());
    }

    [TestMethod]
    public void Live_readback_merge_preserves_user_fixed_rpm_and_custom_curves_across_strategy_switches()
    {
        var merge = typeof(FanWorkspaceV2).GetMethod("MergeLiveReadbackDraft", BindingFlags.Static | BindingFlags.NonPublic)!;
        FanCurveState Merge(FanControlPlan? plan, int profile, FanCurveState? previous) =>
            (FanCurveState)merge.Invoke(null, [plan, profile, previous])!;

        var customCpu = new[] { new CurvePoint(30, 25), new CurvePoint(60, 100), new CurvePoint(100, 100) };
        var customGpu = new[] { new CurvePoint(30, 30), new CurvePoint(65, 90), new CurvePoint(100, 100) };
        var customShared = new[] { new CurvePoint(30, 20), new CurvePoint(60, 95), new CurvePoint(100, 100) };
        var previous = new FanCurveState(1, true, customCpu, customGpu, customShared, "Fixed", 4500) { MaximumRpm = 4200 };

        // Returning to EC Auto (null plan) must NOT reset FixedRpm back to 3000 or wipe custom curves.
        var afterAuto = Merge(null, 1, previous);
        Assert.AreEqual("Auto", afterAuto.Strategy);
        Assert.AreEqual(4500, afterAuto.FixedRpm);
        Assert.IsTrue(afterAuto.IsShared);
        CollectionAssert.AreEqual(customCpu, afterAuto.Cpu);
        CollectionAssert.AreEqual(customGpu, afterAuto.Gpu);
        CollectionAssert.AreEqual(customShared, afterAuto.Shared);

        // Switching into shared Curve must preserve independent Cpu/Gpu drafts.
        var sharedCurvePlan = new FanControlPlan([new(35, 30), new(60, 100), new(100, 100)]) { Strategy = "Curve" };
        var afterCurve = Merge(sharedCurvePlan, 1, afterAuto);
        Assert.AreEqual("Curve", afterCurve.Strategy);
        Assert.AreEqual(4500, afterCurve.FixedRpm);
        Assert.IsTrue(afterCurve.IsShared);
        CollectionAssert.AreEqual(customCpu, afterCurve.Cpu);
        CollectionAssert.AreEqual(customGpu, afterCurve.Gpu);
        Assert.AreEqual(35, afterCurve.Shared[0].Temperature);
    }

    private static FanCurveState Project(FanControlPlan plan, int profile)
    {
        var method = typeof(FanWorkspaceV2).GetMethod("CreateReadbackDraft", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(method, "Live restore and save-current need one shared readback projection");
        return (FanCurveState)method.Invoke(null, [plan, profile])!;
    }
}
