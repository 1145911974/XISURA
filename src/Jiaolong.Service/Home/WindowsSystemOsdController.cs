using System.ComponentModel;
using System.Runtime.InteropServices;
using System.ServiceProcess;

namespace Jiaolong.Service.Home;

public interface ISystemOsdController
{
    bool IsAvailable { get; }
    bool? ReadEnabled(bool forceRefresh = false);
    bool TrySetEnabled(bool enabled, out string? error);
}

/// <summary>
/// Controls the OEM PC hotkey OSD service (BLDHotKeyService / BLDFnHotkeyUtility.exe)
/// via Windows SCM so QuickSettingKind.Osd toggles system hotkey OSD rather than software notifications.
/// </summary>
public sealed class WindowsSystemOsdController(string serviceName = WindowsSystemOsdController.DefaultServiceName) : ISystemOsdController
{
    public const string DefaultServiceName = "BLDHotKeyService";
    private const uint ScManagerConnect = 0x0001;
    private const uint ServiceQueryStatus = 0x0004;
    private const uint ServiceChangeConfig = 0x0002;
    private const uint ServiceAutoStart = 0x00000002;
    private const uint ServiceDemandStart = 0x00000003;
    private const uint ServiceNoChange = 0xFFFFFFFF;
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan AvailabilityCacheTtl = TimeSpan.FromSeconds(5);

    private readonly object cacheGate = new();
    private bool? cachedAvailable;
    private DateTimeOffset cachedAvailableAt = DateTimeOffset.MinValue;
    private bool? cachedEnabled;
    private DateTimeOffset cachedEnabledAt = DateTimeOffset.MinValue;

    public bool IsAvailable
    {
        get
        {
            var now = DateTimeOffset.UtcNow;
            lock (cacheGate)
            {
                if (cachedAvailable is bool available && now - cachedAvailableAt < AvailabilityCacheTtl)
                    return available;
            }
            bool detected = CheckServiceInstalled();
            lock (cacheGate)
            {
                cachedAvailable = detected;
                cachedAvailableAt = now;
            }
            return detected;
        }
    }

    public bool? ReadEnabled(bool forceRefresh = false)
    {
        var now = DateTimeOffset.UtcNow;
        lock (cacheGate)
        {
            if (!forceRefresh && cachedEnabled is { } value && now - cachedEnabledAt < CacheTtl)
                return value;
        }
        bool? current = ReadServiceRunningState();
        lock (cacheGate)
        {
            cachedEnabled = current;
            cachedEnabledAt = now;
        }
        return current;
    }

    public bool TrySetEnabled(bool enabled, out string? error)
    {
        error = null;
        try
        {
            if (!CheckServiceInstalled())
            {
                InvalidateCache();
                error = "systemOsdServiceNotInstalled";
                return false;
            }

            using var controller = new ServiceController(serviceName);
            controller.Refresh();

            if (enabled)
            {
                // Set Automatic before Start() so a disabled service can start cleanly.
                SetStartType(ServiceAutoStart);
                controller.Refresh();
                if (controller.Status == ServiceControllerStatus.StopPending)
                    controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
                if (controller.Status != ServiceControllerStatus.Running &&
                    controller.Status != ServiceControllerStatus.StartPending)
                    controller.Start();
                controller.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(10));
            }
            else
            {
                if (controller.Status == ServiceControllerStatus.StartPending)
                    controller.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(10));
                if (controller.Status != ServiceControllerStatus.Stopped &&
                    controller.Status != ServiceControllerStatus.StopPending)
                    controller.Stop();
                if (controller.Status != ServiceControllerStatus.Stopped)
                    controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
                SetStartType(ServiceDemandStart);
            }

            InvalidateCache();
            bool? verified = ReadEnabled(forceRefresh: true);
            if (verified != enabled)
            {
                error = $"systemOsdStateMismatch:expected={enabled};actual={verified}";
                return false;
            }
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ServiceProcess.TimeoutException or Win32Exception)
        {
            InvalidateCache();
            error = ex.Message;
            return false;
        }
    }

    private void InvalidateCache()
    {
        lock (cacheGate)
        {
            cachedAvailable = null;
            cachedAvailableAt = DateTimeOffset.MinValue;
            cachedEnabled = null;
            cachedEnabledAt = DateTimeOffset.MinValue;
        }
    }

    private bool CheckServiceInstalled()
    {
        IntPtr scm = OpenSCManagerW(null, null, ScManagerConnect);
        if (scm == IntPtr.Zero) return false;
        try
        {
            IntPtr service = OpenServiceW(scm, serviceName, ServiceQueryStatus);
            if (service == IntPtr.Zero) return false;
            CloseServiceHandle(service);
            return true;
        }
        finally
        {
            CloseServiceHandle(scm);
        }
    }

    private bool? ReadServiceRunningState()
    {
        try
        {
            using var controller = new ServiceController(serviceName);
            controller.Refresh();
            return controller.Status switch
            {
                ServiceControllerStatus.Running or ServiceControllerStatus.StartPending => true,
                ServiceControllerStatus.Stopped or ServiceControllerStatus.StopPending => false,
                _ => null
            };
        }
        catch
        {
            return null;
        }
    }

    private void SetStartType(uint startType)
    {
        IntPtr scm = OpenSCManagerW(null, null, ScManagerConnect);
        if (scm == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "OpenSCManagerW failed");
        try
        {
            IntPtr service = OpenServiceW(scm, serviceName, ServiceChangeConfig);
            if (service == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "OpenServiceW failed");
            try
            {
                if (!ChangeServiceConfigW(service, ServiceNoChange, startType, ServiceNoChange,
                        null, null, IntPtr.Zero, null, null, null, null))
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "ChangeServiceConfigW failed");
            }
            finally
            {
                CloseServiceHandle(service);
            }
        }
        finally
        {
            CloseServiceHandle(scm);
        }
    }

    [DllImport("advapi32.dll", EntryPoint = "OpenSCManagerW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenSCManagerW(string? machineName, string? databaseName, uint desiredAccess);

    [DllImport("advapi32.dll", EntryPoint = "OpenServiceW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenServiceW(IntPtr scManager, string serviceName, uint desiredAccess);

    [DllImport("advapi32.dll", EntryPoint = "ChangeServiceConfigW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ChangeServiceConfigW(
        IntPtr service,
        uint serviceType,
        uint startType,
        uint errorControl,
        string? binaryPathName,
        string? loadOrderGroup,
        IntPtr tagId,
        string? dependencies,
        string? serviceStartName,
        string? password,
        string? displayName);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseServiceHandle(IntPtr handle);
}
