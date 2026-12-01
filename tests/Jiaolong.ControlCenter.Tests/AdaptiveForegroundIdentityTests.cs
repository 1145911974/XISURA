using System.Diagnostics;
using System.Security.Principal;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class AdaptiveForegroundIdentityTests
{
    [TestMethod]
    public void Foreground_process_name_requires_matching_owner_and_session()
    {
        using var process = Process.GetCurrentProcess();
        using var identity = WindowsIdentity.GetCurrent();
        string sid = identity.User!.Value;
        Assert.AreEqual(Path.GetFileName(Environment.ProcessPath),
            AdaptiveRuntimeSignals.ReadProcessExecutable(process.Id, sid, process.SessionId));
        Assert.IsNull(AdaptiveRuntimeSignals.ReadProcessExecutable(process.Id, "S-1-0-0", process.SessionId),
            "A foreground process belonging to another SID cannot select this user's application rule.");
        Assert.IsNull(AdaptiveRuntimeSignals.ReadProcessExecutable(process.Id, sid, process.SessionId + 1));
        Assert.IsNull(AdaptiveRuntimeSignals.ReadProcessExecutable(0, sid, process.SessionId));
        Assert.IsNull(AdaptiveRuntimeSignals.ReadProcessExecutable(-1, sid, process.SessionId));
    }
}
