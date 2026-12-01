using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Fan_official_ceiling_without_owned_baseline_does_not_release_external_auto_plan()
    {
        using var fixture = new Fixture();
        var external = new FanControlPlan([]) { Strategy = "Auto", MaximumRpm = 4500 };
        var handle = await fixture.Begin(null);
        fixture.Provider.ControlStateTransform = controls => controls with { ActiveFanControlPlan = external };
        var writes = new List<HardwareCommand>();
        fixture.Provider.BeforeWrite = command => { writes.Add(command); return Task.CompletedTask; };
        var key = PresetKey.Create(ControlModeId.Gaming, 2);
        var original = FanPreset(key, false);
        var payload = original.Payload.EnumerateObject().ToDictionary(property => property.Name, property => property.Value);
        payload["strategy"] = JsonSerializer.SerializeToElement("Auto");
        payload["maximumRpm"] = JsonSerializer.SerializeToElement(4500);
        var preset = original with
        {
            Payload = JsonSerializer.SerializeToElement(payload),
            Settings = new() { ["strategy"] = SettingRequest.Set("Auto"), ["maximumRpm"] = SettingRequest.Official }
        };
        Assert.IsTrue(PresetValidation.Validate(preset).IsValid);
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new PublishPresetCatalogCommand(Guid.NewGuid(), 0, [preset]), handle)).State);
        var id = Guid.NewGuid();
        var result = await fixture.Write(new ApplyControlRequestCommand(id, new(id, 0, ControlOrigin.PresetUse,
            ControlModeId.Gaming, PerformanceMode.Turbo, [new(ControlPageId.Fan, true, key, 1)])), handle);
        Assert.AreEqual(CommandState.Applied, result.State, JsonSerializer.Serialize(result.Error));
        Assert.IsFalse(writes.Any(command => command is SetFanControlCommand or ReleaseFanControlCommand),
            "Official without a captured owned baseline must not mutate an external Auto target");
    }
}
