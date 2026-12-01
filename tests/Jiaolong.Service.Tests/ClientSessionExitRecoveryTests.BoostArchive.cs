using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

public sealed partial class ClientSessionExitRecoveryTests
{
    private static async Task<(ClientControlSessionSnapshot Session, ControlJournalSnapshot Journal)> SeedBoostReceipts(Fixture fixture, int count, bool complete)
    {
        var handle = await fixture.Begin(null);
        if (complete) Assert.AreEqual(CommandState.Applied, (await fixture.End(handle)).State);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var session = (ClientControlSessionSnapshot)typeof(HomeServiceRuntime).GetField("activeClientSession", flags)!.GetValue(fixture.Runtime)!;
        var saved = await fixture.Journal.ReadAsync(CancellationToken.None);
        var receipts = Enumerable.Range(0, count).Select(index =>
        {
            Guid id = Guid.NewGuid();
            byte[] original = new byte[40]; BitConverter.GetBytes(40u | 1u << 16).CopyTo(original, 0);
            BitConverter.GetBytes(17u).CopyTo(original, 4); original[12] = (byte)index;
            byte[] target = original.ToArray(); BitConverter.GetBytes(23u).CopyTo(target, 4);
            var operation = new UnresolvedControlOperation(id, DateTimeOffset.UtcNow, session.Identity,
                new(1, handle.HardwareEpoch, 1, ControlModeId.Office, fixture.Provider.Mode, [], []))
            { OwnerSid = session.OwnerSid, CommandKind = nameof(SetGpuVoltageBoostCommand),
                GpuVoltageBoost = new(session.ServiceSessionId, handle.HardwareEpoch, session.OwnerSid, id, session.Identity,
                    new(0x28E010DE, 1, 1, 1, 1, 1), original, target) { ClientSessionId = handle.SessionId } };
            return new GpuVoltageBoostSettlement(operation, DateTimeOffset.UtcNow);
        }).ToArray();
        saved = saved with { GpuVoltageBoostSettlements = receipts };
        await File.WriteAllTextAsync(Path.Combine(fixture.Root, "control-execution.json"),
            JsonSerializer.Serialize(saved, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        typeof(ControlExecutionJournal).GetField("snapshot", flags)!.SetValue(fixture.Journal, null);
        return (session, saved);
    }

    [TestMethod]
    [DataRow(127)]
    [DataRow(128)]
    public async Task Completed_capture_archives_full_boost_receipts_and_reclaims_capacity_without_resetting_control_state(int count)
    {
        using var fixture = new Fixture();
        var original = await SeedBoostReceipts(fixture, count, complete: true);
        var next = await fixture.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        Assert.AreEqual(CommandState.Applied, next.State);
        var saved = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.AreEqual(0, saved.GpuVoltageBoostSettlements.Length);
        string path = Path.Combine(fixture.Root, "completed-client-sessions", original.Session.Handle.SessionId.ToString("N") + ".json");
        var archive = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
        var receipts = archive["gpuVoltageBoostSettlements"]!.Deserialize<GpuVoltageBoostSettlement[]>(new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.IsTrue(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(original.Journal.GpuVoltageBoostSettlements),
            JsonSerializer.SerializeToElement(receipts)), "Archive must retain every original byte and operation scope.");
        Assert.AreEqual(original.Journal.Unresolved.Length, saved.Unresolved.Length);
    }

    [TestMethod]
    public async Task Unfinished_capture_retains_boost_receipts_and_never_archives_them()
    {
        using var fixture = new Fixture();
        var original = await SeedBoostReceipts(fixture, 128, complete: false);
        var next = await fixture.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        var saved = await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None);
        Assert.IsTrue(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(original.Journal), JsonSerializer.SerializeToElement(saved)));
        Assert.IsFalse(File.Exists(Path.Combine(fixture.Root, "completed-client-sessions", original.Session.Handle.SessionId.ToString("N") + ".json")));
    }

    [TestMethod]
    public async Task Boost_archive_conflict_retains_journal_receipts_and_never_overwrites_existing_evidence()
    {
        using var fixture = new Fixture();
        var original = await SeedBoostReceipts(fixture, 128, complete: true);
        string path = Path.Combine(fixture.Root, "completed-client-sessions", original.Session.Handle.SessionId.ToString("N") + ".json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        const string evidence = "{ \"preserved\": true }";
        await File.WriteAllTextAsync(path, evidence);
        var next = await fixture.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None);
        Assert.AreNotEqual(CommandState.Applied, next.State);
        Assert.AreEqual(evidence, await File.ReadAllTextAsync(path));
        Assert.IsTrue(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(original.Journal),
            JsonSerializer.SerializeToElement(await new ControlExecutionJournal(fixture.Root).ReadAsync(CancellationToken.None))));
    }
    [TestMethod]
    [DataRow("verified")]
    [DataRow("missing")]
    [DataRow("conflict")]
    [DataRow("nullHandle")]
    public async Task Historical_multi_capture_receipts_reclaim_only_exactly_archived_completed_evidence(string scenario)
    {
        using var first = new Fixture();
        using var second = new Fixture();
        var oldFirst = await SeedBoostReceipts(first, 64, complete: true);
        var oldSecond = await SeedBoostReceipts(second, 64, complete: true);
        foreach (var fixture in new[] { first, second })
            Assert.AreEqual(CommandState.Applied, (await fixture.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(), fixture.Owner, CancellationToken.None)).State);
        using var current = new Fixture();
        var capture = await SeedBoostReceipts(current, 0, complete: true);
        var full = capture.Journal with { GpuVoltageBoostSettlements =
            [.. oldFirst.Journal.GpuVoltageBoostSettlements, .. oldSecond.Journal.GpuVoltageBoostSettlements] };
        string journalPath = Path.Combine(current.Root, "control-execution.json");
        await File.WriteAllTextAsync(journalPath, JsonSerializer.Serialize(full, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(ControlExecutionJournal).GetField("snapshot", flags)!.SetValue(current.Journal, null);
        string archiveRoot = Path.Combine(current.Root, "completed-client-sessions");
        Directory.CreateDirectory(archiveRoot);
        string FirstPath() => Path.Combine(archiveRoot, oldFirst.Session.Handle.SessionId.ToString("N") + ".json");
        string secondPath = Path.Combine(archiveRoot, oldSecond.Session.Handle.SessionId.ToString("N") + ".json");
        File.Copy(Path.Combine(first.Root, "completed-client-sessions", oldFirst.Session.Handle.SessionId.ToString("N") + ".json"), FirstPath());
        if (scenario != "missing")
            File.Copy(Path.Combine(second.Root, "completed-client-sessions", oldSecond.Session.Handle.SessionId.ToString("N") + ".json"), secondPath);
        if (scenario == "conflict")
        {
            var archive = JsonNode.Parse(await File.ReadAllTextAsync(secondPath))!;
            archive["gpuVoltageBoostSettlements"]![0]!["originalOperation"]!["gpuVoltageBoost"]!["original"] = Convert.ToBase64String(new byte[40]);
            await File.WriteAllTextAsync(secondPath, archive.ToJsonString());
        }
        if (scenario == "nullHandle")
        {
            var archive = JsonNode.Parse(await File.ReadAllTextAsync(secondPath))!;
            archive["session"]!["handle"] = null;
            await File.WriteAllTextAsync(secondPath, archive.ToJsonString());
        }
        string? secondEvidence = File.Exists(secondPath) ? await File.ReadAllTextAsync(secondPath) : null;
        var next = await current.Runtime.BeginClientControlSessionAsync(Guid.NewGuid(), current.Owner, CancellationToken.None);
        var remaining = await new ControlExecutionJournal(current.Root).ReadAsync(CancellationToken.None);
        Assert.AreEqual(scenario == "verified" ? 0 : 64, remaining.GpuVoltageBoostSettlements.Length,
            "Only receipts proved by their original completed archive can leave the active journal.");
        if (scenario is "verified" or "nullHandle") Assert.AreEqual(CommandState.Applied, next.State);
        else Assert.IsTrue(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(oldSecond.Journal.GpuVoltageBoostSettlements),
            JsonSerializer.SerializeToElement(remaining.GpuVoltageBoostSettlements)));
        if (secondEvidence is not null) Assert.AreEqual(secondEvidence, await File.ReadAllTextAsync(secondPath));
        var firstArchive = JsonNode.Parse(await File.ReadAllTextAsync(FirstPath()))!;
        Assert.IsTrue(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(oldFirst.Journal.GpuVoltageBoostSettlements),
            JsonSerializer.SerializeToElement(firstArchive["gpuVoltageBoostSettlements"]!.Deserialize<GpuVoltageBoostSettlement[]>(new JsonSerializerOptions(JsonSerializerDefaults.Web)))));
        Assert.IsTrue(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(capture.Journal.Current), JsonSerializer.SerializeToElement(remaining.Current)),
            "Archiving cannot reset control state.");
    }

}
