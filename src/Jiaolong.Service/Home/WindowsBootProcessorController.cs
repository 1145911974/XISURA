using System.Diagnostics;
using System.Globalization;
using System.Management;
using System.Text.RegularExpressions;

namespace Jiaolong.Service.Home;

public sealed partial class WindowsBootProcessorController
{
    private readonly Func<IReadOnlyList<string>, (int ExitCode, string Output)> runner;
    private readonly Func<int> readInstalledLogicalProcessors;
    private int? cachedInstalledLogical;

    public WindowsBootProcessorController(
        Func<IReadOnlyList<string>, (int ExitCode, string Output)>? runner = null,
        Func<int>? readInstalledLogicalProcessors = null)
    {
        this.runner = runner ?? RunBcdEdit;
        this.readInstalledLogicalProcessors = readInstalledLogicalProcessors ?? QueryInstalledLogicalProcessors;
    }

    public int InstalledLogicalProcessors => cachedInstalledLogical ??= Math.Clamp(readInstalledLogicalProcessors(), 1, 64);

    public int? ReadConfiguredLimit()
    {
        var (exitCode, output) = runner(["/enum", "{current}"]);
        if (exitCode != 0)
            throw new InvalidOperationException("bcdeditReadFailed");
        return ParseNumProc(output);
    }

    public (bool Changed, int? AppliedLimit) ApplyLimit(int? logicalProcessors)
    {
        int maxLogical = InstalledLogicalProcessors;
        if (logicalProcessors is int requested && (requested < 1 || requested > maxLogical))
            throw new ArgumentOutOfRangeException(nameof(logicalProcessors), $"Boot processor limit must be between 1 and {maxLogical}.");

        int? before = ReadConfiguredLimit();
        if (before == logicalProcessors)
            return (false, before);

        if (logicalProcessors is int target)
        {
            var (exitCode, _) = runner(["/set", "{current}", "numproc", target.ToString(CultureInfo.InvariantCulture)]);
            if (exitCode != 0)
                throw new InvalidOperationException("bcdeditWriteFailed");
        }
        else
        {
            var (exitCode, _) = runner(["/deletevalue", "{current}", "numproc"]);
            if (exitCode != 0)
                throw new InvalidOperationException("bcdeditDeleteFailed");
        }

        int? after = ReadConfiguredLimit();
        if (after != logicalProcessors)
            throw new InvalidOperationException("bcdeditReadbackMismatch");
        return (true, after);
    }

    public static int? ParseNumProc(string? bcdOutput)
    {
        if (string.IsNullOrWhiteSpace(bcdOutput)) return null;
        var match = NumProcRegex().Match(bcdOutput);
        return match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int count) && count is >= 1 and <= 64
            ? count : null;
    }

    private static (int ExitCode, string Output) RunBcdEdit(IReadOnlyList<string> arguments)
    {
        string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "bcdedit.exe");
        if (!File.Exists(exe))
            throw new FileNotFoundException("bcdedit.exe not found.", exe);
        var info = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string arg in arguments) info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new InvalidOperationException("Failed to start bcdedit.exe.");
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        if (!process.WaitForExit(8_000))
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            throw new TimeoutException("bcdedit.exe timed out.");
        }
        return (process.ExitCode, string.IsNullOrEmpty(stderr) ? stdout : stdout + Environment.NewLine + stderr);
    }

    private static int QueryInstalledLogicalProcessors()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT NumberOfLogicalProcessors FROM Win32_Processor");
            int total = 0;
            foreach (ManagementBaseObject item in searcher.Get())
            {
                if (item["NumberOfLogicalProcessors"] is uint count) total += (int)count;
                else if (item["NumberOfLogicalProcessors"] is int signed && signed > 0) total += signed;
            }
            if (total > 0) return total;
        }
        catch
        {
        }
        return Environment.ProcessorCount;
    }

    [GeneratedRegex(@"^\s*numproc\s+(\d+)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NumProcRegex();
}
