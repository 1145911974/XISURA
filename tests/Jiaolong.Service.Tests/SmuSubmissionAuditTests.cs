using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class SmuSubmissionAuditTests
{
    [TestMethod]
    public async Task Lost_reply_is_persisted_and_prevents_another_submission()
    {
        string root = Path.Combine(Path.GetTempPath(), "XisuraSmuAudit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var submission = new CpuSmuSubmission(Guid.NewGuid(), new("MRID6-23", "V35", "cpu", "gpu"),
                "owner", Guid.Empty, Guid.Empty, 1, CpuSmuLimitField.SlowPptMilliwatts, 55000, DateTimeOffset.UtcNow);
            int writes = 0;
            var result = await HomeServiceRuntime.SubmitSmuWithAuditAsync(root, submission,
                () => { writes++; throw new IOException("reply lost"); }, CancellationToken.None);
            Assert.AreEqual("Unknown", result.SubmissionStatus);
            Assert.IsTrue(await HomeServiceRuntime.HasUnresolvedSmuSubmissionAsync(root, CancellationToken.None));
            var second = await HomeServiceRuntime.SubmitSmuWithAuditAsync(root, submission with { OperationId = Guid.NewGuid() },
                () => { writes++; return Task.FromResult(result); }, CancellationToken.None);
            Assert.AreEqual(CommandState.RecoveryRequired, second.State);
            Assert.AreEqual(1, writes);
        }
        finally { Directory.Delete(root, recursive: true); }
    }
}
