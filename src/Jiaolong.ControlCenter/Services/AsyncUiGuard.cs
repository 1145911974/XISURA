namespace Jiaolong_ControlCenter.Services;

public static class AsyncUiGuard
{
    public static async Task RunAsync(
        Func<Task> action,
        string operationName,
        string? userErrorMessage = null,
        Action<string>? logger = null,
        Action<string>? userFeedback = null)
    {
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            var log = logger ?? AppRuntimeLog.Write;
            log($"[{DateTime.Now:O}] {operationName} failed: {ex}\n");
            if (!string.IsNullOrWhiteSpace(userErrorMessage))
            {
                try
                {
                    var notify = userFeedback ?? (message => StatusIslandHub.Show(message, StatusIslandTone.Error, autoHide: true));
                    notify(userErrorMessage);
                }
                catch (Exception feedbackEx)
                {
                    log($"[{DateTime.Now:O}] {operationName} feedback failed: {feedbackEx}\n");
                }
            }
        }
    }
}
