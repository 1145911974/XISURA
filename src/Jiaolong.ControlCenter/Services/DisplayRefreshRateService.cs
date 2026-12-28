using System.Runtime.InteropServices;

namespace Jiaolong_ControlCenter.Services;

public static class DisplayRefreshRateService
{
    private const int EnumCurrentSettings = -1;
    private const uint CdsUpdateRegistry = 0x00000001;
    private const uint DmDisplayFrequency = 0x00400000;
    private const int DispChangeSuccessful = 0;

    public static int? SelectPowerRefreshRate(IReadOnlyList<int> supportedRates, bool onAcPower)
    {
        if (supportedRates is null || supportedRates.Count == 0)
            return null;

        int[] sorted = supportedRates
            .Where(rate => rate > 1)
            .Distinct()
            .OrderBy(rate => rate)
            .ToArray();
        if (sorted.Length < 2)
            return null;

        if (onAcPower)
            return sorted[^1];

        if (Array.IndexOf(sorted, 60) >= 0)
            return 60;

        int fallback = sorted.FirstOrDefault(rate => rate >= 48);
        return fallback > 0 ? fallback : sorted[0];
    }

    public static int? ReadCurrentRefreshRate()
    {
        var current = CreateDevMode();
        if (!EnumDisplaySettingsEx(null, EnumCurrentSettings, ref current, 0))
            return null;
        return current.dmDisplayFrequency > 1 ? (int)current.dmDisplayFrequency : null;
    }

    public static IReadOnlyList<int> ReadSupportedRefreshRates()
    {
        var current = CreateDevMode();
        if (!EnumDisplaySettingsEx(null, EnumCurrentSettings, ref current, 0))
            return [];

        var rates = new SortedSet<int>();
        for (int index = 0; ; index++)
        {
            var mode = CreateDevMode();
            if (!EnumDisplaySettingsEx(null, index, ref mode, 0))
                break;

            if (mode.dmPelsWidth == current.dmPelsWidth &&
                mode.dmPelsHeight == current.dmPelsHeight &&
                mode.dmBitsPerPel == current.dmBitsPerPel &&
                mode.dmDisplayOrientation == current.dmDisplayOrientation &&
                mode.dmDisplayFrequency > 1)
            {
                rates.Add((int)mode.dmDisplayFrequency);
            }
        }

        return rates.ToArray();
    }

    public static bool TrySetRefreshRate(int targetHz, out string? error)
    {
        error = null;
        var current = CreateDevMode();
        if (!EnumDisplaySettingsEx(null, EnumCurrentSettings, ref current, 0))
        {
            error = "未能读取当前显示器模式";
            return false;
        }

        if (current.dmDisplayFrequency == (uint)targetHz)
            return true;

        DEVMODEW? match = null;
        for (int index = 0; ; index++)
        {
            var candidate = CreateDevMode();
            if (!EnumDisplaySettingsEx(null, index, ref candidate, 0))
                break;

            if (candidate.dmPelsWidth == current.dmPelsWidth &&
                candidate.dmPelsHeight == current.dmPelsHeight &&
                candidate.dmBitsPerPel == current.dmBitsPerPel &&
                candidate.dmDisplayOrientation == current.dmDisplayOrientation &&
                candidate.dmDisplayFrequency == (uint)targetHz)
            {
                match = candidate;
                break;
            }
        }

        if (match is not { } targetMode)
        {
            error = $"当前分辨率不支持 {targetHz} Hz";
            return false;
        }

        targetMode.dmFields = DmDisplayFrequency;
        int status = ChangeDisplaySettingsEx(null, ref targetMode, IntPtr.Zero, CdsUpdateRegistry, IntPtr.Zero);
        if (status == DispChangeSuccessful)
            return true;

        error = $"系统拒绝切换至 {targetHz} Hz（代码 {status}）";
        return false;
    }

    private static DEVMODEW CreateDevMode() => new()
    {
        dmSize = (ushort)Marshal.SizeOf<DEVMODEW>()
    };

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplaySettingsExW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplaySettingsEx(string? lpszDeviceName, int iModeNum, ref DEVMODEW lpDevMode, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "ChangeDisplaySettingsExW")]
    private static extern int ChangeDisplaySettingsEx(string? lpszDeviceName, ref DEVMODEW lpDevMode, IntPtr hwnd, uint dwFlags, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODEW
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        public ushort dmSpecVersion;
        public ushort dmDriverVersion;
        public ushort dmSize;
        public ushort dmDriverExtra;
        public uint dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public uint dmDisplayOrientation;
        public uint dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel;
        public uint dmPelsWidth;
        public uint dmPelsHeight;
        public uint dmDisplayFlags;
        public uint dmDisplayFrequency;
        public uint dmICMMethod;
        public uint dmICMIntent;
        public uint dmMediaType;
        public uint dmDitherType;
        public uint dmReserved1;
        public uint dmReserved2;
        public uint dmPanningWidth;
        public uint dmPanningHeight;
    }
}
