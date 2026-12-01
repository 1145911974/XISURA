using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class OemSubmissionTests
{
    [TestMethod]
    public async Task Successful_submission_is_durable_unverified_and_never_replayed()
    {
        await WithRoot(async root =>
        {
            var id = Guid.NewGuid();
            int writes = 0;
            Task<CommandResult> Dispatch() { writes++; return Task.FromResult(Applied(id)); }
            var result = await Submit(root, id, Dispatch);
            Assert.AreEqual(CommandState.Applied, result.State);
            Assert.AreEqual("SubmittedUnverified", Status(result, "SubmissionStatus"));
            Assert.AreEqual("Unavailable", Status(result, "RestorationStatus"));
            var saved = await Read(root, id);
            Assert.AreEqual("SubmittedUnverified", saved.GetProperty("status").GetString());
            Assert.IsFalse(saved.TryGetProperty("baseline", out _));
            Assert.AreEqual(CommandState.RecoveryRequired, (await Submit(root, id, Dispatch)).State);
            Assert.AreEqual(1, writes);
        });
    }

    [TestMethod]
    public async Task Lost_response_is_unknown_and_blocks_new_operation_ids()
    {
        await WithRoot(async root =>
        {
            var id = Guid.NewGuid();
            int writes = 0;
            var result = await Submit(root, id, () => { writes++; throw new IOException("reply lost"); });
            Assert.AreEqual(HardwareMutation.Unknown, result.Mutation);
            Assert.AreEqual("Unknown", Status(result, "SubmissionStatus"));
            Assert.AreEqual("Unknown", (await Read(root, id)).GetProperty("status").GetString());
            Assert.AreEqual(CommandState.RecoveryRequired, (await Submit(root, Guid.NewGuid(), () =>
            { writes++; return Task.FromResult(Applied(id)); })).State);
            Assert.AreEqual(1, writes);
        });
    }

    [TestMethod]
    public async Task Pre_cancel_or_unwritable_audit_never_dispatches()
    {
        await WithRoot(async root =>
        {
            int writes = 0;
            Task<CommandResult> Dispatch() { writes++; return Task.FromResult(Applied(Guid.NewGuid())); }
            await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => Submit(root, Guid.NewGuid(), Dispatch, new(true)));
            await File.WriteAllTextAsync(Path.Combine(root, "cpu-oem-submissions"), "blocked");
            Assert.AreEqual(CommandState.RecoveryRequired, (await Submit(root, Guid.NewGuid(), Dispatch)).State);
            Assert.AreEqual(0, writes);
        });
    }

    [TestMethod]
    public async Task Missing_or_corrupt_index_and_missing_record_fail_closed()
    {
        await WithRoot(async root =>
        {
            var id = Guid.NewGuid();
            await Submit(root, id, () => Task.FromResult(Applied(id)));
            Assert.IsFalse(await HomeServiceRuntime.HasUnresolvedOemSubmissionAsync(root, CancellationToken.None));
            string index = Path.Combine(root, "cpu-oem-submission-index.json");
            string original = await File.ReadAllTextAsync(index);
            File.Delete(index);
            Assert.IsTrue(await HomeServiceRuntime.HasUnresolvedOemSubmissionAsync(root, CancellationToken.None));
            await File.WriteAllTextAsync(index, "not json");
            Assert.IsTrue(await HomeServiceRuntime.HasUnresolvedOemSubmissionAsync(root, CancellationToken.None));
            await File.WriteAllTextAsync(index, original);
            File.Delete(Path.Combine(root, "cpu-oem-submissions", id.ToString("N") + ".json"));
            Assert.IsTrue(await HomeServiceRuntime.HasUnresolvedOemSubmissionAsync(root, CancellationToken.None));
        });
    }

    [TestMethod]
    public async Task Post_dispatch_cancel_is_unknown_without_rollback()
    {
        await WithRoot(async root =>
        {
            var id = Guid.NewGuid();
            int writes = 0;
            var result = await Submit(root, id, () => { writes++; throw new OperationCanceledException("sent"); });
            Assert.AreEqual(CommandState.RecoveryRequired, result.State);
            Assert.AreEqual("Unknown", (await Read(root, id)).GetProperty("status").GetString());
            Assert.AreEqual(1, writes);
        });
    }

    [TestMethod]
    public async Task Final_audit_failure_preserves_unknown_without_retry()
    {
        await WithRoot(async root =>
        {
            var id = Guid.NewGuid();
            int writes = 0;
            var result = await Submit(root, id, () =>
            {
                writes++;
                string path = Path.Combine(root, "cpu-oem-submissions", id.ToString("N") + ".json");
                File.Delete(path);
                Directory.CreateDirectory(path);
                return Task.FromResult(Applied(id));
            });
            Assert.AreEqual(CommandState.RecoveryRequired, result.State);
            Assert.AreEqual("Unknown", result.SubmissionStatus);
            Assert.AreEqual(1, writes);
        });
    }

    private static string? Status(CommandResult result, string property) =>
        typeof(CommandResult).GetProperty(property)?.GetValue(result) as string;

    private static CommandResult Applied(Guid id) => new(id, CommandState.Applied, null,
        RequiredUserAction.None, null, false) { Mutation = HardwareMutation.Changed };

    private static Task<CommandResult> Submit(string root, Guid id, Func<Task<CommandResult>> dispatch,
        CancellationToken token = default) => HomeServiceRuntime.SubmitOemWithAuditAsync(root,
            new(id, new("MRID6-23", "V35", "cpu", "gpu"), "owner", Guid.Empty, Guid.Empty, 1,
                CpuOemLimitField.TemperatureLimitC, 85, DateTimeOffset.UtcNow), dispatch, token);

    private static async Task<JsonElement> Read(string root, Guid id) =>
        JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(root, "cpu-oem-submissions", id.ToString("N") + ".json"))).RootElement.Clone();

    private static async Task WithRoot(Func<string, Task> run)
    {
        string root = Path.Combine(Path.GetTempPath(), "XisuraOemSubmissionTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try { await run(root); }
        finally { Directory.Delete(root, recursive: true); }
    }
}
