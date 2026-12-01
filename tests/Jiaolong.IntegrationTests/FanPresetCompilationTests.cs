using System.Reflection;
using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;
using Jiaolong_ControlCenter.Prototype.Controls;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.IntegrationTests;

[TestClass]
public sealed class FanPresetCompilationTests
{
    [TestMethod]
    public void Saved_strategy_and_layout_compile_their_targets_without_reusing_live_targets()
    {
        var initial = DefaultControlPresets.Create(ControlPageId.Fan, PresetKey.Create(ControlModeId.Gaming, 1));
        Assert.IsNotNull(CommandValidation.Validate(new SetFanControlCommand(Guid.NewGuid(), new FanControlPlan([]), true)));
        Assert.IsNotNull(CommandValidation.Validate(new SetFanControlCommand(Guid.NewGuid(),
            new FanControlPlan([new(40, 50)]) { Strategy = "Fixed", FixedRpm = 3000 }, true)));
        var draft = initial.Payload.Deserialize<FanCurveState>()!;
        var shared = Save(initial, draft with { Strategy = "Curve", IsShared = true });
        var independent = Save(initial, draft with { Strategy = "Curve" });
        var cases = new[]
        {
            Save(initial, draft with { Strategy = "Fixed" }),
            independent,
            shared,
            Save(shared, draft with { Strategy = "Curve", IsShared = false }),
            Save(independent, draft with { Strategy = "Curve", IsShared = true })
        };
        // Only compile DTOs: no provider, transport, service host, IPC, or hardware is instantiated.
        var stale = new FanControlPlan([new(30, 1), new(95, 2)])
        { Strategy = "Fixed", FixedRpm = 5700, GpuPoints = [new(30, 3), new(95, 4)] };
        var previousAuto = new FanControlPlan([]) { Strategy = "Auto", MaximumRpm = 1900 };
        foreach (var saved in cases)
        foreach (var live in new FanControlPlan?[] { null, stale, previousAuto })
        {
            var selected = saved.Payload.Deserialize<FanCurveState>()!;
            string[] active = selected.Strategy == "Fixed" ? ["strategy", "fixedRpm"] :
                selected.IsShared ? ["strategy", "isShared", "shared"] : ["strategy", "isShared", "cpu", "gpu"];
            // Inactive fields deliberately lack write capabilities, so leaked intents fail compilation.
            var capabilities = new CapabilitySnapshot([])
            {
                Fields = active.Select(field => new FieldCapability(field, CapabilityState.Available, true, true,
                    null, null, null, "", "fixture", "PreservesSelectedMode", DateTimeOffset.UtcNow, 7)).ToArray()
            };
            var page = new CompiledControlPage(new(ControlPageId.Fan, true, saved.Key, 1), saved.Settings, []);
            var plan = (CompiledControlPlan)Invoke("CompileTransient", new[] { page }, 1L, capabilities, 7L);
            CollectionAssert.AreEquivalent(active, plan.Pages.Single().Settings.Keys.ToArray());
            var commands = (HardwareCommand[])Invoke("Commands", ControlPageId.Fan, plan.Pages.Single().Settings,
                new HomeControlState(null, false, []) { ActiveFanControlPlan = live });
            var command = commands.Single() as SetFanControlCommand;
            Assert.IsNotNull(command);
            Assert.IsNull(CommandValidation.Validate(command));
            Assert.AreEqual(selected.Strategy, command.Plan.Strategy);
            Assert.IsNull(command.Plan.MaximumRpm, "Previous automatic ceiling must not leak into a different strategy.");
            if (selected.Strategy == "Fixed") Assert.AreEqual(selected.FixedRpm, command.Plan.FixedRpm);
            else
            {
                CollectionAssert.AreEqual(Points(selected.IsShared ? selected.Shared : selected.Cpu), command.Plan.Points);
                if (selected.IsShared) Assert.IsNull(command.Plan.GpuPoints);
                else CollectionAssert.AreEqual(Points(selected.Gpu), command.Plan.GpuPoints);
            }
        }
    }

    private static PagePresetEnvelope Save(PagePresetEnvelope previous, FanCurveState draft) =>
        PresetCatalogController.MergeDraft(previous, previous.DisplayName, JsonSerializer.SerializeToElement(draft));

    private static FanPoint[] Points(CurvePoint[] points) => points.Select(point => new FanPoint(point.Temperature, point.TargetPercent)).ToArray();

    // Production internals stay internal; reflection invokes the real compiler without changing its API.
    private static object Invoke(string method, params object[] arguments) => typeof(ControlPlanCompiler)
        .GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, arguments)!;
}
