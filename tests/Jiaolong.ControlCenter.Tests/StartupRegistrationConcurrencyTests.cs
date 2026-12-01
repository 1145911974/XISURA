using Jiaolong_ControlCenter.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class StartupRegistrationConcurrencyTests
{
    [TestMethod]
    public async Task User_disable_after_repair_reads_enabled_remains_disabled()
    {
        using var read = new ManualResetEventSlim();
        using var releaseRepair = new ManualResetEventSlim();
        using var disableStarted = new ManualResetEventSlim();
        using var disabled = new ManualResetEventSlim();
        bool enabled = true;
        var repair = Task.Factory.StartNew(() => StartupRegistrationService.RepairRegistration(() =>
        {
            bool previous = enabled;
            read.Set();
            if (!releaseRepair.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException("Repair was not released.");
            return previous;
        }, () => enabled = true), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        Task? disable = null;
        try
        {
            Assert.IsTrue(read.Wait(TimeSpan.FromSeconds(5)), "Repair did not reach its enabled check.");
            disable = Task.Factory.StartNew(() =>
            {
                disableStarted.Set();
                StartupRegistrationService.DisableRegistration(null, () => { enabled = false; disabled.Set(); });
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            Assert.IsTrue(disableStarted.Wait(TimeSpan.FromSeconds(5)), "Disable worker did not start.");
            // Old code completes Disable here, then stale repair enables it again.
            disabled.Wait(TimeSpan.FromMilliseconds(500));
        }
        finally
        {
            releaseRepair.Set();
            await (disable is null ? repair : Task.WhenAll(repair, disable)).WaitAsync(TimeSpan.FromSeconds(15));
        }
        Assert.IsFalse(enabled, "Background startup repair undid the user's completed Disable.");
    }
}
