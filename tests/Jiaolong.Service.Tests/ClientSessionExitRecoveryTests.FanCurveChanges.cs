using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    [TestMethod]
    public async Task Changed_curve_and_shared_layout_dispatch_with_session_authority_and_restore_on_exit()
    {
        using var fixture = new Fixture();
        var handle = await fixture.Begin(null);
        var initial = new FanControlPlan([new(30, 30), new(100, 100)])
            { GpuPoints = [new(30, 30), new(100, 100)] };
        Assert.AreEqual(CommandState.Applied, (await fixture.Write(new SetFanControlCommand(Guid.NewGuid(), initial, true), handle)).State);
        var writes = new List<HardwareCommand>();
        fixture.Provider.BeforeWrite = command => { writes.Add(command); return Task.CompletedTask; };
        var key = PresetKey.Create(ControlModeId.Gaming, 2);
        var changed = new[] { new { Temperature = 30, TargetPercent = 45 }, new { Temperature = 100, TargetPercent = 100 } };
        for (int revision = 1; revision <= 3; revision++)
        {
            bool shared = revision == 2;
            var original = FanPreset(key, false);
            var payload = original.Payload.EnumerateObject().ToDictionary(property => property.Name, property => property.Value);
            payload["strategy"] = JsonSerializer.SerializeToElement("Curve");
            payload["isShared"] = JsonSerializer.SerializeToElement(shared);
            foreach (string field in new[] { "cpu", "gpu", "shared" }) payload[field] = JsonSerializer.SerializeToElement(changed);
            var settings = new Dictionary<string, SettingRequest>
                { ["strategy"] = SettingRequest.Set("Curve"), ["isShared"] = SettingRequest.Set(shared) };
            foreach (string field in shared ? new[] { "shared" } : new[] { "cpu", "gpu" }) settings[field] = SettingRequest.Set(changed);
            var preset = original with { Revision = revision, Payload = JsonSerializer.SerializeToElement(payload), Settings = settings };
            Assert.IsTrue(PresetValidation.Validate(preset).IsValid);
            Assert.AreEqual(CommandState.Applied, (await fixture.Write(new PublishPresetCatalogCommand(Guid.NewGuid(), revision - 1, [preset]), handle)).State);
            var id = Guid.NewGuid();
            var result = await fixture.Write(new ApplyControlRequestCommand(id, new(id, 0, ControlOrigin.PresetUse,
                ControlModeId.Gaming, PerformanceMode.Turbo, [new(ControlPageId.Fan, true, key, revision)])), handle);
            Assert.AreEqual(CommandState.Applied, result.State, JsonSerializer.Serialize(result.Error));
            Assert.AreEqual(revision, writes.OfType<SetFanControlCommand>().Count(), "Numeric changes and either layout switch must dispatch");
            var actual = fixture.Provider.Controls.ActiveFanControlPlan!;
            Assert.AreEqual(45, actual.Points[0].Percent);
            Assert.AreEqual(shared, actual.GpuPoints is null);
            var journal = await fixture.Journal.ReadAsync(CancellationToken.None);
            Assert.AreEqual(handle.SessionId, journal.Current!.Fields["fan.cpu"].ClientSessionId);
            Assert.AreEqual(id, journal.Current.Fields["fan.cpu"].OwnerOperationId);
        }
        Assert.AreEqual(CommandState.Applied, (await fixture.End(handle)).State);
        Assert.IsNull(fixture.Provider.Controls.ActiveFanControlPlan);
        Assert.AreEqual(0, (await fixture.Journal.ReadAsync(CancellationToken.None)).Current!.Fields.Count);
    }
}
