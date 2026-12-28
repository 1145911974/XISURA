using System.Text.RegularExpressions;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class AsyncVoidExceptionGuardTests
{
    [TestMethod]
    public async Task AsyncUiGuard_swallows_OperationCanceledException_without_logging_or_feedback()
    {
        var logs = new List<string>();
        var feedback = new List<string>();
        var finallyRan = false;

        await AsyncUiGuard.RunAsync(
            async () =>
            {
                try
                {
                    await Task.Yield();
                    throw new OperationCanceledException("cancelled");
                }
                finally
                {
                    finallyRan = true;
                }
            },
            "Test.Cancel",
            "不应显示该错误",
            logs.Add,
            feedback.Add);

        Assert.IsTrue(finallyRan, "Inner finally cleanup must still execute on cancellation.");
        Assert.AreEqual(0, logs.Count, "Cancellation should not be logged as an unexpected failure.");
        Assert.AreEqual(0, feedback.Count, "Cancellation should not emit an error toast.");
    }

    [TestMethod]
    public async Task AsyncUiGuard_logs_and_shows_user_feedback_on_non_cancel_exception_while_preserving_finally()
    {
        var logs = new List<string>();
        var feedback = new List<string>();
        var finallyRan = false;

        await AsyncUiGuard.RunAsync(
            async () =>
            {
                try
                {
                    await Task.Yield();
                    throw new InvalidOperationException("boom");
                }
                finally
                {
                    finallyRan = true;
                }
            },
            "Test.Action",
            "操作失败，请重试。",
            logs.Add,
            feedback.Add);

        Assert.IsTrue(finallyRan, "Inner finally cleanup must still execute on unexpected exception.");
        Assert.AreEqual(1, logs.Count);
        StringAssert.Contains(logs[0], "Test.Action");
        StringAssert.Contains(logs[0], "boom");
        CollectionAssert.AreEqual(new[] { "操作失败，请重试。" }, feedback);
    }

    [TestMethod]
    public async Task AsyncUiGuard_omits_user_feedback_when_message_is_null()
    {
        var logs = new List<string>();
        var feedback = new List<string>();

        await AsyncUiGuard.RunAsync(
            () => Task.FromException(new IOException("disk")),
            "Test.Lifecycle",
            userErrorMessage: null,
            logger: logs.Add,
            userFeedback: feedback.Add);

        Assert.AreEqual(1, logs.Count);
        StringAssert.Contains(logs[0], "Test.Lifecycle");
        Assert.AreEqual(0, feedback.Count, "Lifecycle/background handlers should log without emitting a toast.");
    }

    [TestMethod]
    public async Task AsyncUiGuard_handles_feedback_callback_exception_gracefully()
    {
        var logs = new List<string>();

        await AsyncUiGuard.RunAsync(
            () => Task.FromException(new InvalidOperationException("primary")),
            "Test.FeedbackFailure",
            "操作失败，请重试。",
            logs.Add,
            _ => throw new InvalidOperationException("toast-failed"));

        Assert.AreEqual(2, logs.Count);
        StringAssert.Contains(logs[0], "primary");
        StringAssert.Contains(logs[1], "toast-failed");
    }

    [TestMethod]
    public void Active_prototype_async_void_handlers_catch_unexpected_exceptions_and_critical_actions_notify_user()
    {
        var protoRoot = Path.Combine(TestSourceRoot.Path, "src", "Jiaolong.ControlCenter", "Prototype");
        var controlsDir = Path.Combine(protoRoot, "Controls");
        var files = new List<string> { Path.Combine(protoRoot, "PrototypeWindow.xaml.cs") };
        files.AddRange(Directory.GetFiles(controlsDir, "*WorkspaceV2*.cs"));
        files.Add(Path.Combine(controlsDir, "PrototypePageWorkspace.xaml.cs"));
        files = files.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();

        var criticalWithFeedback = new HashSet<string>(StringComparer.Ordinal)
        {
            "PrototypeWindow.xaml.cs::OnModeRequested",
            "Controls\\AutomationWorkspaceV2.CpuFollow.cs::OnAuthorizeCpuFollow",
            "Controls\\AutomationWorkspaceV2.xaml.cs::OnUseStrategy",
            "Controls\\AutomationWorkspaceV2.xaml.cs::OnRestoreMap",
            "Controls\\FanWorkspaceV2.xaml.cs::OnUsePreset",
            "Controls\\FanWorkspaceV2.xaml.cs::OnSavePreset",
            "Controls\\GpuWorkspaceV2.Presets.cs::OnUseGpuPreset",
            "Controls\\GpuWorkspaceV2.xaml.cs::OnSavePresetRequested",
            "Controls\\LightingWorkspaceV2.xaml.cs::OnUsePreset",
            "Controls\\LightingWorkspaceV2.xaml.cs::OnSave",
            "Controls\\LightingWorkspaceV2.xaml.cs::OnResetClick",
            "Controls\\PerformanceWorkspaceV2.xaml.cs::OnUsePresetClick",
            "Controls\\PerformanceWorkspaceV2.xaml.cs::OnSavePresetClick",
            "Controls\\PrototypePageWorkspace.xaml.cs::OnMuxModeCardClick",
            "Controls\\PrototypePageWorkspace.xaml.cs::OnFanApply",
            "Controls\\PrototypePageWorkspace.xaml.cs::OnFanRelease"
        };

        var signature = new Regex(
            @"(?m)^[ \t]*(?:public|private|protected|internal)\s+async\s+void\s+(\w+)\s*\([^)]*\)",
            RegexOptions.CultureInvariant);

        var unguarded = new List<string>();
        var missingFeedback = new List<string>();
        foreach (var file in files)
        {
            Assert.IsTrue(File.Exists(file), $"Missing expected file: {file}");
            var text = File.ReadAllText(file);
            foreach (Match match in signature.Matches(text))
            {
                var name = match.Groups[1].Value;
                var pos = match.Index + match.Length;
                while (pos < text.Length && char.IsWhiteSpace(text[pos])) pos++;
                var rel = Path.GetRelativePath(protoRoot, file);
                var key = $"{rel}::{name}";
                if (pos + 1 < text.Length && text[pos] == '=' && text[pos + 1] == '>')
                {
                    unguarded.Add($"{key} (expression-bodied)");
                    continue;
                }
                if (pos >= text.Length || text[pos] != '{')
                    continue;
                var body = ExtractBraceBody(text, pos);
                bool usesGuard = body.Contains("AsyncUiGuard.RunAsync(", StringComparison.Ordinal);
                bool hasTryCatch = Regex.IsMatch(body, @"\btry\b") && Regex.IsMatch(body, @"\bcatch\b");
                if (!usesGuard && !hasTryCatch)
                    unguarded.Add(key);
                if (criticalWithFeedback.Contains(key))
                {
                    bool hasUserMessage = Regex.IsMatch(body, @",\s*""[^""]*[\u4e00-\u9fff]+[^""]*""\s*\)\s*;");
                    if (!usesGuard || !hasUserMessage)
                        missingFeedback.Add(key);
                }
            }
        }

        Assert.AreEqual(0, unguarded.Count, "Unguarded async void handlers:\n" + string.Join("\n", unguarded));
        Assert.AreEqual(0, missingFeedback.Count, "Critical async void handlers missing user feedback:\n" + string.Join("\n", missingFeedback));
    }

    private static string ExtractBraceBody(string text, int openIndex)
    {
        var depth = 0;
        char? inString = null;
        for (var i = openIndex; i < text.Length; i++)
        {
            var ch = text[i];
            if (inString is char quote)
            {
                if (ch == '\\' && i + 1 < text.Length) { i++; continue; }
                if (ch == quote) inString = null;
                continue;
            }
            if (ch == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                var nl = text.IndexOf('\n', i);
                if (nl < 0) break;
                i = nl;
                continue;
            }
            if (ch == '/' && i + 1 < text.Length && text[i + 1] == '*')
            {
                var end = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (end < 0) break;
                i = end + 1;
                continue;
            }
            if (ch is '"' or '\'') { inString = ch; continue; }
            if (ch == '{') depth++;
            else if (ch == '}')
            {
                depth--;
                if (depth == 0) return text.Substring(openIndex + 1, i - openIndex - 1);
            }
        }
        return text[(openIndex + 1)..];
    }
}
