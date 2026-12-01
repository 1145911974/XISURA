using System.Text.Json;
using System.Text.Json.Nodes;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class CpuSubmissionProvenanceTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Audit_preserves_binding_and_automatic_revision_in_pending_and_completed_records(bool oem)
    {
        string root = Path.Combine(Path.GetTempPath(), "XisuraProvenance-" + Guid.NewGuid().ToString("N"));
        var operation = Guid.NewGuid();
        var binding = new PresetSubmissionReference(new(ControlModeId.Office, 2), 7,
            oem ? CpuUnverifiedSubmissionField.OemSplWatts : CpuUnverifiedSubmissionField.SmuSlowPptMilliwatts,
            oem ? 55 : 55000);
        var identity = new HardwareIdentity("MRID6-23", "V35", "cpu", "gpu");
        string directory = Path.Combine(root, oem ? "cpu-oem-submissions" : "cpu-smu-submissions");
        async Task CheckAsync(string status)
        {
            var record = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(directory, operation.ToString("N") + ".json")))!;
            var index = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(root, oem ? "cpu-oem-submission-index.json" : "cpu-smu-submission-index.json")))!;
            Assert.IsTrue(JsonNode.DeepEquals(record, index));
            Assert.AreEqual(status, record["status"]!.GetValue<string>());
            Assert.AreEqual(19L, record["automaticConfigurationRevision"]!.GetValue<long>());
            Assert.AreEqual(binding, record["presetSubmission"]!.Deserialize<PresetSubmissionReference>(new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        }
        async Task<CommandResult> Dispatch()
        {
            await CheckAsync("Pending");
            return new(operation, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.Changed };
        }
        try
        {
            if (oem)
                await HomeServiceRuntime.SubmitOemWithAuditAsync(root,
                    new(operation, identity, "owner", Guid.NewGuid(), Guid.NewGuid(), 1, CpuOemLimitField.SplWatts, 55, DateTimeOffset.UtcNow)
                    { PresetSubmission = binding, AutomaticConfigurationRevision = 19 }, Dispatch, CancellationToken.None);
            else
                await HomeServiceRuntime.SubmitSmuWithAuditAsync(root,
                    new(operation, identity, "owner", Guid.NewGuid(), Guid.NewGuid(), 1, CpuSmuLimitField.SlowPptMilliwatts, 55000, DateTimeOffset.UtcNow)
                    { PresetSubmission = binding, AutomaticConfigurationRevision = 19 }, Dispatch, CancellationToken.None);
            await CheckAsync("SubmittedUnverified");
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [TestMethod]
    public void Old_audit_json_has_no_fabricated_provenance()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var record = new CpuOemSubmission(Guid.NewGuid(), new("MRID6-23", "V35", "cpu", "gpu"),
            "owner", Guid.NewGuid(), Guid.NewGuid(), 1, CpuOemLimitField.SplWatts, 55, DateTimeOffset.UtcNow);
        var legacy = JsonSerializer.SerializeToNode(record, options)!;
        legacy.AsObject().Remove("presetSubmission");
        legacy.AsObject().Remove("automaticConfigurationRevision");
        var oem = legacy.Deserialize<CpuOemSubmission>(options)!;
        var smu = legacy.Deserialize<CpuSmuSubmission>(options)!;
        Assert.IsNull(oem.PresetSubmission);
        Assert.IsNull(oem.AutomaticConfigurationRevision);
        Assert.IsNull(smu.PresetSubmission);
        Assert.IsNull(smu.AutomaticConfigurationRevision);
    }
}
