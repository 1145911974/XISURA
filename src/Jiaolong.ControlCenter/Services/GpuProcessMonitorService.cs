using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace Jiaolong_ControlCenter.Services;

public sealed record DgpuProcessEntry(int Pid, string ProcessName, string Kind, int? MemoryMb);

/// <summary>
/// Queries active NVIDIA dGPU processes via nvidia-smi without bypassing hardware controls.
/// Helps diagnose which background applications are keeping the RTX dGPU awake and consuming battery.
/// </summary>
public sealed class GpuProcessMonitorService
{
    public static string? FindNvidiaSmiPath()
    {
        var system32 = Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe");
        if (File.Exists(system32)) return system32;
        var programFiles = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "NVIDIA Corporation", "NVSMI", "nvidia-smi.exe");
        return File.Exists(programFiles) ? programFiles : null;
    }

    public static IReadOnlyList<DgpuProcessEntry> ParseComputeAppsOutput(string output)
    {
        if (string.IsNullOrWhiteSpace(output)) return Array.Empty<DgpuProcessEntry>();
        var list = new List<DgpuProcessEntry>();
        foreach (var raw in output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var lastComma = raw.LastIndexOf(',');
            if (lastComma <= 0) continue;
            var firstComma = raw.IndexOf(',');
            if (firstComma <= 0 || firstComma >= lastComma) continue;
            if (!int.TryParse(raw[..firstComma].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int pid) || pid <= 0)
                continue;
            var rawName = raw[(firstComma + 1)..lastComma].Trim();
            var name = Path.GetFileName(rawName);
            if (string.IsNullOrWhiteSpace(name)) name = rawName;
            if (string.IsNullOrWhiteSpace(name)) continue;
            var memToken = raw[(lastComma + 1)..].Trim();
            int? memoryMb = int.TryParse(memToken, NumberStyles.Integer, CultureInfo.InvariantCulture, out int mb) && mb >= 0
                ? mb
                : null;
            list.Add(new DgpuProcessEntry(pid, name, "C", memoryMb));
        }
        return list;
    }

    public static IReadOnlyList<DgpuProcessEntry> ParsePmonOutput(string output)
    {
        if (string.IsNullOrWhiteSpace(output)) return Array.Empty<DgpuProcessEntry>();
        var merged = new Dictionary<int, DgpuProcessEntry>();
        foreach (var raw in output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (raw.StartsWith('#')) continue;
            var parts = raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            // nvidia-smi pmon -c 1 -s mu: gpu pid type sm mem enc dec fb command
            if (parts.Length < 9) continue;
            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int pid) || pid <= 0)
                continue;
            string kind = parts[2].Trim().ToUpperInvariant();
            if (kind is not ("C" or "G" or "C+G")) kind = "G";
            int? memoryMb = int.TryParse(parts[^2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int fbMb) && fbMb >= 0
                ? fbMb
                : null;
            string command = Path.GetFileName(parts[^1].Trim());
            if (string.IsNullOrWhiteSpace(command) || command == "-") continue;

            if (merged.TryGetValue(pid, out var existing))
            {
                string combinedKind = existing.Kind == kind ? kind : "C+G";
                int? combinedMem = Math.Max(existing.MemoryMb ?? -1, memoryMb ?? -1) is >= 0 and int m ? m : null;
                merged[pid] = existing with { Kind = combinedKind, MemoryMb = combinedMem };
            }
            else
            {
                merged[pid] = new DgpuProcessEntry(pid, command, kind, memoryMb);
            }
        }
        return merged.Values
            .OrderByDescending(e => e.MemoryMb ?? 0)
            .ThenBy(e => e.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<DgpuProcessEntry> MergeProcessLists(
        IReadOnlyList<DgpuProcessEntry> pmonEntries,
        IReadOnlyList<DgpuProcessEntry> computeEntries)
    {
        var merged = new Dictionary<int, DgpuProcessEntry>();
        foreach (var entry in pmonEntries)
            merged[entry.Pid] = entry;
        foreach (var entry in computeEntries)
        {
            if (merged.TryGetValue(entry.Pid, out var existing))
            {
                string kind = existing.Kind.Contains('G') && !existing.Kind.Contains('C') ? "C+G" : existing.Kind;
                int? mem = Math.Max(existing.MemoryMb ?? -1, entry.MemoryMb ?? -1) is >= 0 and int m ? m : null;
                merged[entry.Pid] = existing with { Kind = kind, MemoryMb = mem };
            }
            else
            {
                merged[entry.Pid] = entry;
            }
        }
        return merged.Values
            .OrderByDescending(e => e.MemoryMb ?? 0)
            .ThenBy(e => e.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<IReadOnlyList<DgpuProcessEntry>> QueryActiveProcessesAsync(CancellationToken token)
    {
        var path = FindNvidiaSmiPath();
        if (path is null) return Array.Empty<DgpuProcessEntry>();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(4));

        var pmonTask = RunProcessAsync(path, ["pmon", "-c", "1", "-s", "mu"], timeoutCts.Token);
        var computeTask = RunProcessAsync(path, ["--query-compute-apps=pid,process_name,used_gpu_memory", "--format=csv,noheader,nounits"], timeoutCts.Token);
        await Task.WhenAll(pmonTask, computeTask);

        return MergeProcessLists(
            ParsePmonOutput(await pmonTask),
            ParseComputeAppsOutput(await computeTask));
    }

    private static async Task<string> RunProcessAsync(string path, IReadOnlyList<string> args, CancellationToken token)
    {
        try
        {
            var start = new ProcessStartInfo(path)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            foreach (var arg in args) start.ArgumentList.Add(arg);
            using var process = Process.Start(start);
            if (process is null) return string.Empty;
            var outputTask = process.StandardOutput.ReadToEndAsync(token);
            await process.WaitForExitAsync(token);
            string text = await outputTask;
            return process.ExitCode == 0 ? text : string.Empty;
        }
        catch (OperationCanceledException) { return string.Empty; }
        catch { return string.Empty; }
    }
}
