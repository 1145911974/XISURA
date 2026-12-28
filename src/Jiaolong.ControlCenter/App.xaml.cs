using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;
using Jiaolong_ControlCenter.Prototype;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Jiaolong_ControlCenter;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : Application
{
    private Window? _window;
    private bool restorePending;

    internal void RestoreExistingWindow()
    {
        if (_window is null) { restorePending = true; return; }
        restorePending = false;
        if (_window is PrototypeWindow prototype) prototype.RestoreExistingWindow();
        else
        {
            _window.AppWindow.Show();
            if (_window.AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
                presenter.Restore();
            _window.Activate();
        }
    }

    /// <summary>
    /// Initializes the singleton application object.  This is the first line of authored code
    /// executed, and as such is the logical equivalent of main() or WinMain().
    /// </summary>
    public App()
    {
        Services.AppRuntimeLog.EnableForApplication();
        Services.AppRuntimeLog.Write($"[{DateTimeOffset.Now:O}] client.started; version={typeof(App).Assembly.GetName().Version}; session={Guid.NewGuid():N}\n");
        InitializeComponent();
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            try
            {
                Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] AppDomain Unhandled: {e.ExceptionObject}\n");
            }
            catch { }
        };
        TaskScheduler.UnobservedTaskException += (s, e) =>
        {
            try
            {
                Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] UnobservedTask: {e.Exception}\n");
            }
            catch { }
        };
        UnhandledException += (s, e) =>
        {
            try
            {
                Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] Unhandled: {e.Message}\n{e.Exception}\n");
            }
            catch { }
        };
        AppDomain.CurrentDomain.ProcessExit += (s, e) =>
        {
            try
            {
                Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] ProcessExit triggered! StackTrace:\n{Environment.StackTrace}\n");
            }
            catch { }
        };
    }

    /// <summary>
    /// Invoked when the application is launched.
    /// </summary>
    /// <param name="args">Details about the launch request and process.</param>
    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        try
        {
            Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] OnLaunched started\n");
            var commandLine = Environment.GetCommandLineArgs();
            // Placement is also available in installed builds; fixture pages stay debug-only.
            var acceptanceSecondaryDisplay = commandLine.Any(argument =>
                string.Equals(argument, "--accept-secondary", StringComparison.OrdinalIgnoreCase));
#if DEBUG
            var logoLab = commandLine
                .Any(argument => string.Equals(argument, "--logo-lab", StringComparison.OrdinalIgnoreCase));
            var adaptiveCore = logoLab && commandLine
                .Any(argument => string.Equals(argument, "--adaptive-core", StringComparison.OrdinalIgnoreCase));
            var acceptancePage = commandLine
                .Where(argument => argument.StartsWith("--accept-page=", StringComparison.OrdinalIgnoreCase))
                .Select(argument => argument["--accept-page=".Length..])
                .FirstOrDefault();
            Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] Instantiating window: logoLab={logoLab}, acceptancePage={acceptancePage}\n");
            _window = logoLab
                ? new LogoLabWindow(adaptiveCore)
                : new PrototypeWindow(acceptancePage, acceptanceSecondaryDisplay);
#else
            _window = new PrototypeWindow(acceptanceSecondaryDisplay: acceptanceSecondaryDisplay);
#endif
            Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] Calling _window.Activate()\n");
            if (_window is PrototypeWindow prototype)
            {
                prototype.StartInTray();
#if DEBUG
                if (acceptancePage is not null || acceptanceSecondaryDisplay) prototype.EnsureVisible();
#endif
                if (!IsLaunchedForBackgroundTray(commandLine)) prototype.EnsureVisible();
            }
            else _window.Activate();
            if (restorePending) RestoreExistingWindow();
            if (!PrototypeWindowChrome.IsCandidateBuild)
                _ = Task.Run(() => new Jiaolong_ControlCenter.Services.StartupRegistrationService().RepairEnabledRegistration());
            Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] OnLaunched completed successfully\n");
        }
        catch (Exception ex)
        {
            Jiaolong_ControlCenter.Services.AppRuntimeLog.Write($"[{DateTime.Now:O}] OnLaunched exception: {ex}\n");
            if (_window is null) Exit();
        }
    }

    private static bool IsLaunchedForBackgroundTray(string[] commandLine)
    {
        if (commandLine.Any(arg =>
                string.Equals(arg, "--tray", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(arg, "--background", StringComparison.OrdinalIgnoreCase)))
            return true;

        try
        {
            int parentPid = GetParentProcessId(Environment.ProcessId);
            if (parentPid > 0)
            {
                using var parent = System.Diagnostics.Process.GetProcessById(parentPid);
                var name = parent.ProcessName;
                if (string.Equals(name, "svchost", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "taskeng", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        catch { }
        return false;
    }

    private static int GetParentProcessId(int processId)
    {
        IntPtr snapshot = CreateToolhelp32Snapshot(0x00000002, 0);
        if (snapshot == IntPtr.Zero || snapshot == new IntPtr(-1)) return 0;
        try
        {
            var entry = new PROCESSENTRY32 { dwSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<PROCESSENTRY32>() };
            if (Process32First(snapshot, ref entry))
            {
                do
                {
                    if (entry.th32ProcessID == (uint)processId)
                        return unchecked((int)entry.th32ParentProcessID);
                } while (Process32Next(snapshot, ref entry));
            }
        }
        finally
        {
            CloseHandle(snapshot);
        }
        return 0;
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private struct PROCESSENTRY32
    {
        public uint dwSize;
        public uint cntUsage;
        public uint th32ProcessID;
        public IntPtr th32DefaultHeapID;
        public uint th32ModuleID;
        public uint cntThreads;
        public uint th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szExeFile;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool Process32First(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool Process32Next(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr hObject);
}
