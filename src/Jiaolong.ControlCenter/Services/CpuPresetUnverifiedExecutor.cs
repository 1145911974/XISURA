using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;

namespace Jiaolong_ControlCenter.Services;

public sealed record CpuPresetSubmissionResult(int Submitted, int Total, string Status, CommandResult? Failure = null);

public static class CpuPresetUnverifiedExecutor
{
    public static async Task<CpuPresetSubmissionResult> ExecuteAsync(PagePresetEnvelope preset, bool confirmed,
        Func<bool> isCurrent, Func<HardwareCommand, CancellationToken, Task<CommandResult>> send, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(preset);
        ArgumentNullException.ThrowIfNull(isCurrent);
        ArgumentNullException.ThrowIfNull(send);
        var entries = preset.CpuUnverifiedSubmissions?.ToArray() ?? [];
        if (!confirmed || preset.Revision <= 0 || !PresetValidation.Validate(preset).IsValid)
            return new(0, entries.Length, "NotSubmitted");
        int submitted = 0;
        foreach (var entry in entries)
        {
            token.ThrowIfCancellationRequested();
            if (!isCurrent()) return new(submitted, entries.Length, "Stale");
            var command = CpuPresetSubmissionCommandFactory.Create(
                new(preset.Key, preset.Revision, entry.Field, entry.Value), Guid.NewGuid(), true);
            if (command is null) return new(submitted, entries.Length, "NotSubmitted");
            CommandResult result;
            try { result = await send(command, token); }
            catch (Exception error) when (error is not OutOfMemoryException)
            { return new(submitted, entries.Length, "Unknown"); }
            if (result is not { State: CommandState.Applied, Error: null, SubmissionStatus: "SubmittedUnverified" })
                return new(submitted, entries.Length, "Incomplete", result);
            submitted++;
        }
        return new(submitted, entries.Length, entries.Length == 0 ? "NotSubmitted" : "SubmittedUnverified");
    }

}
