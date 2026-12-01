using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Fan_strategy_change_retains_equal_ceiling_while_release_and_unchanged_remain_distinct()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        var fixedPlan = new FanControlPlan([new(30, 30), new(100, 100)])
            { Strategy = "Fixed", FixedRpm = 3000, MaximumRpm = 4500 };
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetFanControlCommand(Guid.NewGuid(), fixedPlan, true), handle)).State);
        var writes = new List<HardwareCommand>();
        fixture.Provider.BeforeWrite = command => { writes.Add(command); return Task.CompletedTask; };
        var key = PresetKey.Create(ControlModeId.Gaming, 2);

        async Task Apply(bool ceiling, long revision)
        {
            var original = FanPreset(key, false);
            var payload = original.Payload.EnumerateObject().ToDictionary(property => property.Name, property => property.Value);
            payload["strategy"] = JsonSerializer.SerializeToElement("Auto");
            payload["maximumRpm"] = JsonSerializer.SerializeToElement(ceiling ? (int?)4500 : null);
            var preset = original with
            {
                Revision = revision,
                Payload = JsonSerializer.SerializeToElement(payload),
                Settings = new()
                {
                    ["strategy"] = SettingRequest.Set("Auto"),
                    ["maximumRpm"] = ceiling ? SettingRequest.Set(4500) : SettingRequest.Keep
                }
            };
            Assert.IsTrue(PresetValidation.Validate(preset).IsValid);
            Assert.AreEqual(CommandState.Applied, (await fixture.Write(new PublishPresetCatalogCommand(Guid.NewGuid(), revision - 1, [preset]), handle)).State);
            var id = Guid.NewGuid();
            var result = await fixture.Write(new ApplyControlRequestCommand(id, new(id, 0, ControlOrigin.PresetUse,
                ControlModeId.Gaming, PerformanceMode.Turbo, [new(ControlPageId.Fan, true, key, revision)])), handle);
            Assert.AreEqual(CommandState.Applied, result.State, JsonSerializer.Serialize(result.Error));
        }

        // All provider effects and journals are fixture-owned; no hardware or IPC is used.
        await Apply(true, 1);
        Assert.AreEqual("Auto", fixture.Provider.Controls.ActiveFanControlPlan?.Strategy,
            "An equal numeric ceiling must survive the strategy change instead of becoming an EC release");
        Assert.AreEqual(4500, fixture.Provider.Controls.ActiveFanControlPlan?.MaximumRpm);
        Assert.AreEqual(1, writes.OfType<SetFanControlCommand>().Count());
        Assert.AreEqual(0, writes.OfType<ReleaseFanControlCommand>().Count());
        writes.Clear();
        await Apply(true, 2);
        Assert.IsFalse(writes.Any(command => command is SetFanControlCommand or ReleaseFanControlCommand),
            "An unchanged Auto target must not be rewritten");
        await Apply(false, 3);
        Assert.AreEqual(1, writes.OfType<ReleaseFanControlCommand>().Count());
        Assert.IsNull(fixture.Provider.Controls.ActiveFanControlPlan);
    }
}
