using System.Runtime.InteropServices;

namespace Jiaolong_ControlCenter.Services;

public sealed record BatteryHealthSnapshot(
    bool Present,
    int? DesignCapacityMwh,
    int? FullChargedCapacityMwh,
    int? RemainingCapacityMwh,
    int? CycleCount,
    int? VoltageMv,
    bool? PowerOnline,
    bool? Charging)
{
    public static BatteryHealthSnapshot Absent { get; } = new(false, null, null, null, null, null, null, null);

    public int? HealthPercent =>
        Present && DesignCapacityMwh is int design && design > 0 &&
        FullChargedCapacityMwh is int full && full > 0
            ? Math.Clamp((int)Math.Round(full * 100.0 / design), 1, 100)
            : null;

    public string FormatHealthSummary()
    {
        if (!Present) return "交流直供 / 未检测到电池";
        if (HealthPercent is int pct)
            return $"{pct}%（{FullChargedCapacityMwh!.Value / 1000.0:F1} / {DesignCapacityMwh!.Value / 1000.0:F1} Wh）";
        if (FullChargedCapacityMwh is int full && full > 0)
        {
            string baseText = $"满充 {full / 1000.0:F1} Wh";
            return VoltageMv is int mv && mv > 0 ? $"{baseText} · {mv / 1000.0:F2} V" : baseText;
        }
        return "已检测到电池";
    }

    public string FormatCycleSummary()
    {
        if (!Present) return "—";
        var parts = new List<string>(2);
        if (CycleCount is int cycles && cycles > 0)
            parts.Add($"{cycles} 次循环");
        string powerLabel = Charging == true
            ? "充电中"
            : PowerOnline == true
                ? "已接通电源"
                : "电池供电";
        parts.Add(powerLabel);
        return string.Join(" · ", parts);
    }
}

/// <summary>
/// Reads battery wear, cycle count, and live power state directly via Win32 SetupAPI + IOCTL_BATTERY_*
/// with zero WMI overhead.
/// </summary>
public static class WindowsBatteryHealthReader
{
    private static readonly Guid GuidDevClassBattery = new("72631E54-78A4-11D0-BCF7-00AA00B7B32A");
    private const uint DigcfPresent = 0x00000002;
    private const uint DigcfDeviceInterface = 0x00000010;
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint FileShareRead = 0x00000001;
    private const uint FileShareWrite = 0x00000002;
    private const uint OpenExisting = 3;
    private const uint IoctlBatteryQueryTag = 0x00294040;
    private const uint IoctlBatteryQueryInformation = 0x00294044;
    private const uint IoctlBatteryQueryStatus = 0x0029404C;
    private const uint BatteryPowerOnline = 0x00000001;
    private const uint BatteryCharging = 0x00000004;
    private const uint BatteryUnknownCapacity = 0xFFFFFFFF;
    private const uint BatteryUnknownVoltage = 0xFFFFFFFF;
    private static readonly IntPtr InvalidHandleValue = new(-1);

    public static BatteryHealthSnapshot Read()
    {
        IntPtr deviceInfo = IntPtr.Zero;
        try
        {
            Guid classGuid = GuidDevClassBattery;
            deviceInfo = SetupDiGetClassDevs(ref classGuid, null, IntPtr.Zero, DigcfPresent | DigcfDeviceInterface);
            if (deviceInfo == IntPtr.Zero || deviceInfo == InvalidHandleValue)
                return BatteryHealthSnapshot.Absent;

            var interfaceData = new SpDeviceInterfaceData { CbSize = (uint)Marshal.SizeOf<SpDeviceInterfaceData>() };
            if (!SetupDiEnumDeviceInterfaces(deviceInfo, IntPtr.Zero, ref classGuid, 0, ref interfaceData))
                return BatteryHealthSnapshot.Absent;

            SetupDiGetDeviceInterfaceDetail(deviceInfo, ref interfaceData, IntPtr.Zero, 0, out uint requiredSize, IntPtr.Zero);
            if (requiredSize < 8 || requiredSize > 4096)
                return BatteryHealthSnapshot.Absent;

            IntPtr detailBuffer = Marshal.AllocHGlobal((int)requiredSize);
            try
            {
                // On 64-bit Windows SP_DEVICE_INTERFACE_DETAIL_DATA_W.cbSize is 8 bytes.
                Marshal.WriteInt32(detailBuffer, IntPtr.Size == 8 ? 8 : 6);
                if (!SetupDiGetDeviceInterfaceDetail(deviceInfo, ref interfaceData, detailBuffer, requiredSize, out _, IntPtr.Zero))
                    return BatteryHealthSnapshot.Absent;

                string? devicePath = Marshal.PtrToStringUni(IntPtr.Add(detailBuffer, 4));
                if (string.IsNullOrWhiteSpace(devicePath))
                    return BatteryHealthSnapshot.Absent;

                return ReadFromDevicePath(devicePath);
            }
            finally
            {
                Marshal.FreeHGlobal(detailBuffer);
            }
        }
        catch
        {
            return BatteryHealthSnapshot.Absent;
        }
        finally
        {
            if (deviceInfo != IntPtr.Zero && deviceInfo != InvalidHandleValue)
                SetupDiDestroyDeviceInfoList(deviceInfo);
        }
    }

    private static BatteryHealthSnapshot ReadFromDevicePath(string devicePath)
    {
        IntPtr handle = CreateFileW(devicePath, GenericRead | GenericWrite, FileShareRead | FileShareWrite,
            IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        if (handle == InvalidHandleValue)
        {
            handle = CreateFileW(devicePath, GenericRead, FileShareRead | FileShareWrite,
                IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        }
        if (handle == InvalidHandleValue || handle == IntPtr.Zero)
            return BatteryHealthSnapshot.Absent;

        try
        {
            uint waitMs = 0;
            if (!DeviceIoControl(handle, IoctlBatteryQueryTag, ref waitMs, sizeof(uint),
                    out uint tag, sizeof(uint), out _, IntPtr.Zero) || tag == 0)
                return BatteryHealthSnapshot.Absent;

            int? designCap = null;
            int? fullCap = null;
            int? cycleCount = null;
            var queryInfo = new BatteryQueryInformation
            {
                BatteryTag = tag,
                InformationLevel = 0 // BatteryInformation
            };
            if (DeviceIoControl(handle, IoctlBatteryQueryInformation,
                    ref queryInfo, Marshal.SizeOf<BatteryQueryInformation>(),
                    out BatteryInformation info, Marshal.SizeOf<BatteryInformation>(),
                    out _, IntPtr.Zero))
            {
                if (info.DesignedCapacity is > 0 and not BatteryUnknownCapacity)
                    designCap = unchecked((int)info.DesignedCapacity);
                if (info.FullChargedCapacity is > 0 and not BatteryUnknownCapacity)
                    fullCap = unchecked((int)info.FullChargedCapacity);
                if (info.CycleCount is > 0)
                    cycleCount = unchecked((int)info.CycleCount);
            }

            int? remaining = null;
            int? voltageMv = null;
            bool? powerOnline = null;
            bool? charging = null;
            var waitStatus = new BatteryWaitStatus { BatteryTag = tag };
            if (DeviceIoControl(handle, IoctlBatteryQueryStatus,
                    ref waitStatus, Marshal.SizeOf<BatteryWaitStatus>(),
                    out BatteryStatus status, Marshal.SizeOf<BatteryStatus>(),
                    out _, IntPtr.Zero))
            {
                if (status.Capacity != BatteryUnknownCapacity)
                    remaining = unchecked((int)status.Capacity);
                if (status.Voltage is > 0 and not BatteryUnknownVoltage)
                    voltageMv = unchecked((int)status.Voltage);
                powerOnline = (status.PowerState & BatteryPowerOnline) != 0;
                charging = (status.PowerState & BatteryCharging) != 0;
            }

            return new BatteryHealthSnapshot(
                Present: true,
                DesignCapacityMwh: designCap,
                FullChargedCapacityMwh: fullCap,
                RemainingCapacityMwh: remaining,
                CycleCount: cycleCount,
                VoltageMv: voltageMv,
                PowerOnline: powerOnline,
                Charging: charging);
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SpDeviceInterfaceData
    {
        public uint CbSize;
        public Guid InterfaceClassGuid;
        public uint Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BatteryQueryInformation
    {
        public uint BatteryTag;
        public int InformationLevel;
        public int AtRate;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BatteryInformation
    {
        public uint Capabilities;
        public byte Technology;
        public byte Reserved0;
        public byte Reserved1;
        public byte Reserved2;
        public uint Chemistry;
        public uint DesignedCapacity;
        public uint FullChargedCapacity;
        public uint DefaultAlert1;
        public uint DefaultAlert2;
        public uint CriticalBias;
        public uint CycleCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BatteryWaitStatus
    {
        public uint BatteryTag;
        public uint Timeout;
        public uint PowerState;
        public uint LowCapacity;
        public uint HighCapacity;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BatteryStatus
    {
        public uint PowerState;
        public uint Capacity;
        public uint Voltage;
        public int Rate;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, string? enumerator, IntPtr hwndParent, uint flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid, uint memberIndex, ref SpDeviceInterfaceData deviceInterfaceData);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceInfoSet, ref SpDeviceInterfaceData deviceInterfaceData, IntPtr deviceInterfaceDetailData, uint deviceInterfaceDetailDataSize, out uint requiredSize, IntPtr deviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateFileW(string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(IntPtr device, uint ioControlCode, ref uint inBuffer, int inBufferSize, out uint outBuffer, int outBufferSize, out uint bytesReturned, IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(IntPtr device, uint ioControlCode, ref BatteryQueryInformation inBuffer, int inBufferSize, out BatteryInformation outBuffer, int outBufferSize, out uint bytesReturned, IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(IntPtr device, uint ioControlCode, ref BatteryWaitStatus inBuffer, int inBufferSize, out BatteryStatus outBuffer, int outBufferSize, out uint bytesReturned, IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
