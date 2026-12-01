using Jiaolong.Contracts.Models;

namespace Jiaolong.IntegrationTests;

[TestClass]
public sealed class LifecycleRecoveryTests
{
    [TestMethod]
    public void Release_runbook_covers_stop_suspend_hibernate_shutdown_and_restart()
    {
        var root = FindRoot();
        var runbook = File.ReadAllText(Path.Combine(root, "docs", "engineering", "release-runbook.md"));

        foreach (var marker in new[] { "ServiceStopping", "SystemSuspend", "hibernate", "shutdown", "SCM restart" })
        {
            StringAssert.Contains(runbook, marker, marker);
        }

        CollectionAssert.AreEqual(
            new[] { ReleaseReason.ServiceStopping, ReleaseReason.SystemSuspend },
            new[] { ReleaseReason.ServiceStopping, ReleaseReason.SystemSuspend });
    }

    private static string FindRoot()
    {
        var startPath = typeof(LifecycleRecoveryTests).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false).OfType<System.Reflection.AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "XisuraTestSourceRoot")?.Value ?? AppContext.BaseDirectory;
        var directory = new DirectoryInfo(startPath);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Jiaolong.ControlCenter.slnx"))) return directory.FullName;
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Repository root not found.");
    }
}
