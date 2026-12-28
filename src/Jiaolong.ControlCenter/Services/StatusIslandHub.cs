namespace Jiaolong_ControlCenter.Services;

public enum StatusIslandTone
{
    Info,
    Progress,
    Warning,
    Error
}

public sealed record StatusIslandMessage(
    string Text,
    bool AutoHide,
    TimeSpan Duration,
    StatusIslandTone Tone = StatusIslandTone.Info,
    string? ActionLabel = null,
    Action? Action = null);

public static class StatusIslandHub
{
    public static event Action<StatusIslandMessage>? MessagePublished;
    public static event Action? DismissRequested;

    public static string LastMessage { get; private set; } = string.Empty;

    public static TimeSpan DefaultDurationFor(string text) =>
        text.Length > 26 ? TimeSpan.FromSeconds(4.2) : TimeSpan.FromSeconds(3.2);

    public static TimeSpan DefaultDurationFor(string text, StatusIslandTone tone) => tone switch
    {
        StatusIslandTone.Error or StatusIslandTone.Warning =>
            text.Length > 26 ? TimeSpan.FromSeconds(4.8) : TimeSpan.FromSeconds(3.8),
        _ => DefaultDurationFor(text)
    };

    public static void Show(string text, bool autoHide = true, TimeSpan? duration = null)
    {
        var inferredTone = InferTone(text);
        Show(text, inferredTone, autoHide, duration);
    }

    public static void Show(
        string text,
        StatusIslandTone tone,
        bool autoHide = true,
        TimeSpan? duration = null,
        string? actionLabel = null,
        Action? action = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            Dismiss();
            return;
        }

        LastMessage = text;
        MessagePublished?.Invoke(new StatusIslandMessage(
            text,
            autoHide,
            duration ?? DefaultDurationFor(text, tone),
            tone,
            string.IsNullOrWhiteSpace(actionLabel) ? null : actionLabel,
            action));
    }

    public static void Dismiss() => DismissRequested?.Invoke();

    private static StatusIslandTone InferTone(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return StatusIslandTone.Info;
        if (text.Contains("正在", StringComparison.Ordinal) ||
            text.Contains("应用中", StringComparison.Ordinal) ||
            text.Contains("请稍候", StringComparison.Ordinal))
            return StatusIslandTone.Progress;
        if (!text.StartsWith("已完成", StringComparison.Ordinal) &&
            (text.Contains("失败", StringComparison.Ordinal) ||
             text.Contains("未完成", StringComparison.Ordinal) ||
             text.Contains("错误", StringComparison.Ordinal) ||
             text.Contains("不可用", StringComparison.Ordinal)))
            return StatusIslandTone.Error;
        if (text.Contains("未确认", StringComparison.Ordinal) ||
            text.Contains("未应用", StringComparison.Ordinal) ||
            text.Contains("请重试", StringComparison.Ordinal) ||
            text.Contains("警告", StringComparison.Ordinal))
            return StatusIslandTone.Warning;
        return StatusIslandTone.Info;
    }
}
