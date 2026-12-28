using System.Runtime.InteropServices;

namespace Jiaolong_ControlCenter.Services;

/// <summary>
/// Reads and toggles Windows default audio render (speaker) and capture (microphone) endpoint mute states via CoreAudio COM.
/// </summary>
public sealed class WindowsAudioMuteController
{
    private const int ERender = 0;
    private const int ECapture = 1;
    private const int EMedia = 1; // eMultimedia
    private const int ECommunications = 2;
    private static readonly Guid ClsidMmDeviceEnumerator = new("BCDE0395-E52F-467C-8E3D-C4579291692E");
    private static readonly Guid IidIAudioEndpointVolume = new("5CDF2C82-841E-4546-9722-0CF74078229A");

    public bool? ReadMute(bool capture)
    {
        try
        {
            if (GetEndpointVolume(capture) is not { } volume) return null;
            try
            {
                return volume.GetMute(out bool muted) == 0 ? muted : null;
            }
            finally
            {
                Marshal.ReleaseComObject(volume);
            }
        }
        catch
        {
            return null;
        }
    }

    public bool TrySetMute(bool capture, bool mute)
    {
        try
        {
            if (GetEndpointVolume(capture) is not { } volume) return false;
            try
            {
                var ctx = Guid.Empty;
                return volume.SetMute(mute, ref ctx) == 0;
            }
            finally
            {
                Marshal.ReleaseComObject(volume);
            }
        }
        catch
        {
            return false;
        }
    }

    private static IAudioEndpointVolume? GetEndpointVolume(bool capture)
    {
        var type = Type.GetTypeFromCLSID(ClsidMmDeviceEnumerator);
        if (type is null) return null;
        if (Activator.CreateInstance(type) is not IMMDeviceEnumerator enumerator) return null;
        try
        {
            int flow = capture ? ECapture : ERender;
            int role = capture ? ECommunications : EMedia;
            if (enumerator.GetDefaultAudioEndpoint(flow, role, out var device) != 0 || device is null)
            {
                if (capture && enumerator.GetDefaultAudioEndpoint(flow, EMedia, out device) != 0)
                    return null;
                if (device is null) return null;
            }

            try
            {
                var iid = IidIAudioEndpointVolume;
                if (device.Activate(ref iid, 23 /* CLSCTX_ALL */, IntPtr.Zero, out var activated) != 0 ||
                    activated is not IAudioEndpointVolume volume)
                    return null;
                return volume;
            }
            finally
            {
                Marshal.ReleaseComObject(device);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(enumerator);
        }
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, [MarshalAs(UnmanagedType.Interface)] out IMMDevice? endpoint);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object? ppInterface);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr client);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr client);
        [PreserveSig] int GetChannelCount(out uint channelCount);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid eventContext);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid eventContext);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid eventContext);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid eventContext);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid eventContext);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }
}
