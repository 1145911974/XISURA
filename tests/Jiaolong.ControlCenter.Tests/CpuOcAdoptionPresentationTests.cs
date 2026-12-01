using System.Reflection;
using Jiaolong.Contracts.Commands;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class CpuOcAdoptionPresentationTests
{
    [TestMethod]
    public void Preview_lists_exact_values_and_rejects_unknown_or_unverified_evidence_shapes()
    {
        var workspace = Assembly.Load("Jiaolong.ControlCenter").GetType("Jiaolong_ControlCenter.Prototype.Controls.PerformanceWorkspaceV2", true)!;
        var format = workspace.GetMethod("FormatCpuOcAdoptionItems", BindingFlags.NonPublic | BindingFlags.Static)!;
        string? Format(CpuOcAdoptionPreview? preview) => (string?)format.Invoke(null, [preview]);
        var valid = new CpuOcAdoptionPreview(Guid.NewGuid(),
        [new("Enabled", 1, "SubmittedUnverified"), new("ClockMhz", 3800, "SubmittedUnverified"),
         new("VoltageMillivolts", 1000, "SubmittedUnverified")]);
        string text = Format(valid)!;
        StringAssert.Contains(text, "启用");
        StringAssert.Contains(text, "3800 MHz");
        StringAssert.Contains(text, "1000 mV");
        StringAssert.Contains(text, "实际效果未验证");
        Assert.IsNull(Format(null));
        Assert.IsNull(Format(valid with { ChallengeId = Guid.Empty }));
        Assert.IsNull(Format(valid with { Items = [] }));
        Assert.IsNull(Format(valid with { Items = [new("ClockMhz", 3800, "Unknown")] }));
        Assert.IsNull(Format(valid with { Items = [new("Other", 1, "SubmittedUnverified")] }));
    }
}
