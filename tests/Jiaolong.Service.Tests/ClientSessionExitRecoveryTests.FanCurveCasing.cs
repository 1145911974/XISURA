using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Equivalent_saved_curve_node_casing_does_not_dispatch_another_fan_write()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        var current = new FanControlPlan([new(30, 30), new(100, 100)])
            { GpuPoints = [new(30, 40), new(100, 100)] };
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetFanControlCommand(Guid.NewGuid(), current, true), handle)).State);
        var writes = new List<HardwareCommand>();
        fixture.Provider.BeforeWrite = command => { writes.Add(command); return Task.CompletedTask; };
        var key = PresetKey.Create(ControlModeId.Gaming, 2);
        var cpu = JsonSerializer.SerializeToElement(new[] { new { Temperature = 30, TargetPercent = 30 }, new { Temperature = 100, TargetPercent = 100 } });
        var gpu = JsonSerializer.SerializeToElement(new[] { new { Temperature = 30, TargetPercent = 40 }, new { Temperature = 100, TargetPercent = 100 } });
        var original = FanPreset(key, false);
        var payload = original.Payload.EnumerateObject().ToDictionary(property => property.Name, property => property.Value);
        payload["strategy"] = JsonSerializer.SerializeToElement("Curve");
        payload["isShared"] = JsonSerializer.SerializeToElement(false);
        payload["cpu"] = cpu;
        payload["gpu"] = gpu;
        var preset = original with
        {
            Payload = JsonSerializer.SerializeToElement(payload),
            Settings = new()
            {
                ["strategy"] = SettingRequest.Set("Curve"), ["isShared"] = SettingRequest.Set(false),
                ["cpu"] = new(SettingIntent.Set, cpu), ["gpu"] = new(SettingIntent.Set, gpu)
            }
        };
        Assert.IsTrue(PresetValidation.Validate(preset).IsValid);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new PublishPresetCatalogCommand(Guid.NewGuid(), 0, [preset]), handle)).State);
        // Page-follow and explicit use share this resolver; provider and journal remain fixture-only.
        for (int repeat = 0; repeat < 2; repeat++)
        {
            var id = Guid.NewGuid();
            var result = await fixture.Write(new ApplyControlRequestCommand(id, new(id, 0, ControlOrigin.PresetUse,
                ControlModeId.Gaming, PerformanceMode.Turbo, [new(ControlPageId.Fan, true, key, 1)])), handle);
            Assert.AreEqual(CommandState.Applied, result.State, JsonSerializer.Serialize(result.Error));
        }
        Assert.IsFalse(writes.Any(command => command is SetFanControlCommand or ReleaseFanControlCommand),
            "PascalCase saved nodes and camelCase readback describe the same curves; casing alone must not write hardware");
    }
}
