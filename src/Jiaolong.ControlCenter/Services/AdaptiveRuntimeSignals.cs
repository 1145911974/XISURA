using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Windows.System.Power;

namespace Jiaolong_ControlCenter.Services;

public sealed record AdaptiveRuntimeSignals(string Executable, bool Foreground, int? IdleSeconds, bool? BatterySaver)
{
    public static AdaptiveRuntimeSignals Read()
    {
        var executable = ReadForegroundExecutable();
        return new(executable ?? "", executable is not null, ReadIdleSeconds(), ReadBatterySaver());
    }

    public static string[]? ReadRunningExecutables(IEnumerable<string> candidates)
    {
        var requested = candidates.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (requested.Count == 0) return [];
        using var current = Process.GetCurrentProcess();
        using var currentIdentity = WindowsIdentity.GetCurrent();
        var ownerSid = currentIdentity.User?.Value;
        if (ownerSid is null) return null;
        int sessionId = current.SessionId;
        var running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Process[] processes;
        try { processes = Process.GetProcesses(); }
        catch (System.ComponentModel.Win32Exception) { return null; }
        try
        {
            foreach (var process in processes)
            {
                bool requestedProcess = false;
                try
                {
                    var executable = process.ProcessName + ".exe";
                    if (!requested.Contains(executable)) continue;
                    requestedProcess = true;
                    if (process.SessionId != sessionId) continue;
                    // Bind name and ownership to one query-only handle; PID reuse must not mix identities.
                    using var handle = OpenProcess(0x1000, false, process.Id);
                    if (handle.IsInvalid) return null;
                    var path = new StringBuilder(32768); uint length = (uint)path.Capacity;
                    if (!QueryFullProcessImageName(handle, 0, path, ref length) ||
                        !string.Equals(Path.GetFileName(path.ToString()), executable, StringComparison.OrdinalIgnoreCase)) return null;
                    var owned = IsOwnedProcess(handle, ownerSid, sessionId);
                    if (owned is null) return null;
                    if (owned.Value) running.Add(executable);
                }
                catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or UnauthorizedAccessException)
                { if (requestedProcess) return null; }
            }
        }
        finally { foreach (var process in processes) process.Dispose(); }
        return running.ToArray();
    }

    internal static bool? IsOwnedProcess(SafeProcessHandle handle, string ownerSid, int sessionId)
    {
        if (!OpenProcessToken(handle, 0x0008, out var token)) return null;
        using (token)
        {
            using var identity = new WindowsIdentity(token.DangerousGetHandle());
            var sid = identity.User?.Value;
            if (sid is null || !GetTokenInformation(token, 12, out var tokenSession, sizeof(int), out _)) return null;
            return sid == ownerSid && tokenSession == sessionId;
        }
    }

    private static string? ReadForegroundExecutable()
    {
        var window = GetForegroundWindow();
        if (window == IntPtr.Zero || GetWindowThreadProcessId(window, out var processId) == 0 || processId == 0)
            return null;

        try
        {
            using var current = Process.GetCurrentProcess();
            using var identity = WindowsIdentity.GetCurrent();
            var executable = identity.User?.Value is { } sid ? ReadProcessExecutable((int)processId, sid, current.SessionId) : null;
            return GetForegroundWindow() == window && GetWindowThreadProcessId(window, out var latestId) != 0 && latestId == processId
                ? executable : null;
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or UnauthorizedAccessException)
        { return null; }
    }

    internal static string? ReadProcessExecutable(int processId, string ownerSid, int sessionId)
    {
        if (processId <= 0 || string.IsNullOrWhiteSpace(ownerSid) || sessionId <= 0) return null;
        try
        {
            using var handle = OpenProcess(0x1000, false, processId);
            if (handle.IsInvalid || IsOwnedProcess(handle, ownerSid, sessionId) != true) return null;
            var path = new StringBuilder(32768); uint length = (uint)path.Capacity;
            if (!QueryFullProcessImageName(handle, 0, path, ref length)) return null;
            var name = Path.GetFileName(path.ToString());
            return string.IsNullOrEmpty(name) ? null : name;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static int? ReadIdleSeconds()
    {
        var input = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref input)) return null;

        var elapsedMilliseconds = unchecked((uint)Environment.TickCount - input.Time);
        // LASTINPUTINFO is session-local and can report non-monotonic ticks; reject implausible spans.
        return elapsedMilliseconds > int.MaxValue ? null : (int)(elapsedMilliseconds / 1_000);
    }

    private static bool? ReadBatterySaver()
    {
        try
        {
            return PowerManager.EnergySaverStatus switch
            {
                EnergySaverStatus.On => true,
                EnergySaverStatus.Off => false,
                _ => null
            };
        }
        catch (Exception exception) when (exception is InvalidOperationException or COMException)
        {
            return null;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LastInputInfo input);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int processId);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageName(SafeProcessHandle process, uint flags, StringBuilder path, ref uint length);
    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenProcessToken(SafeProcessHandle process, uint access, out SafeAccessTokenHandle token);
    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetTokenInformation(SafeAccessTokenHandle token, int informationClass,
        out int value, int length, out int returnedLength);
}
