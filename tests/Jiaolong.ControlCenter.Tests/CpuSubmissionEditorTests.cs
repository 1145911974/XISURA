using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class CpuSubmissionEditorTests
{
    [TestMethod]
    public void IndependentEditorHasExplicitSaveAndNeverInvokesHardware()
    {
        string source = Source("PerformanceWorkspaceV2.xaml.cs");
        int start = source.IndexOf("private async void OnEditCpuSubmissionsClick", StringComparison.Ordinal);
        int end = source.IndexOf("private async Task<bool> SavePresetToAsync", start, StringComparison.Ordinal);
        string editor = source[start..end];
        StringAssert.Contains(editor, "cpuUnverifiedSubmissions: submissions");
        StringAssert.Contains(editor, "expectedPresetRevision: envelope.Revision");
        StringAssert.Contains(editor, "envelope.Payload");
        StringAssert.Contains(editor, "if (input.Length == 0) continue;");
        StringAssert.Contains(editor, "args.Cancel = true;");
        Assert.IsFalse(editor.Contains("ApplyStoredPresetAsync", StringComparison.Ordinal));
        Assert.IsFalse(editor.Contains("ExecuteAsync", StringComparison.Ordinal));
        Assert.AreEqual(8, System.Text.RegularExpressions.Regex.Matches(editor, @"\(CpuUnverifiedSubmissionField\.").Count);
    }

    [TestMethod]
    public void EntryIsManagementOnlyAndUnknownValuesStayEmpty()
    {
        string xaml = Source("PerformanceWorkspaceV2.xaml");
        string source = Source("PerformanceWorkspaceV2.xaml.cs");
        StringAssert.Contains(xaml, "x:Name=\"CpuSubmissionEditorButton\"");
        StringAssert.Contains(source, "CpuSubmissionEditorButton.Visibility = PresetToolbar.IsEditingPreset ? Visibility.Visible : Visibility.Collapsed;");
        StringAssert.Contains(source, "saved?.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? \"\"");
        StringAssert.Contains(xaml, "OnSubmitSavedCpuItemsClick");
        StringAssert.Contains(source, "latest?.Revision == envelope.Revision");
        StringAssert.Contains(source, "catalog.Saved += OnSaved;");
        StringAssert.Contains(source, "catalog.Saved -= OnSaved;");
        StringAssert.Contains(source, "CpuPresetUnverifiedExecutor.ExecuteAsync(envelope, true, IsCurrent");
        StringAssert.Contains(source, "submittingSession.ExecuteAsync(command, token, CancellationToken.None, HasSameRevisionAsync)");
    }

    private static string Source(string name) => File.ReadAllText(Path.Combine(
        TestSourceRoot.Path, "src", "Jiaolong.ControlCenter", "Prototype", "Controls", name));
}
