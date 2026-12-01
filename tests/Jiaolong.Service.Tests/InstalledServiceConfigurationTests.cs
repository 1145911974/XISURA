using System.ComponentModel;
using Jiaolong.Service.Installation;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class InstalledServiceConfigurationTests
{
    [TestMethod]
    public void Read_only_query_returns_registered_windows_service_command_line()
    {
        var commandLine = InstalledServiceConfiguration.ReadCommandLine("EventLog");
        Assert.IsFalse(string.IsNullOrWhiteSpace(commandLine));
        StringAssert.Contains(commandLine.ToLowerInvariant(), "svchost.exe");
    }

    [TestMethod]
    public void Missing_service_is_not_confused_with_a_service_without_arguments()
    {
        var error = Assert.ThrowsExactly<Win32Exception>(() =>
            InstalledServiceConfiguration.ReadCommandLine("XisuraMissing-" + Guid.NewGuid().ToString("N")));
        Assert.AreEqual(1060, error.NativeErrorCode);
    }
}
