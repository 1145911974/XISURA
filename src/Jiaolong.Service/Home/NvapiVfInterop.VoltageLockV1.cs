namespace Jiaolong.Service.Home;

internal sealed partial class NvapiVfInterop
{
    // Protocol reference: dfwsbylwy/JL16ProAiFan_MRID6-23 commit ce1bfa5973cff70199b98a328f7f8e11b5b742f9, NvApiOC.cpp.
    // The caller must persist the complete original and target before calling WriteVoltageLockV1.
    internal sealed record VoltageLockV1Snapshot(byte[] Raw);

    internal VoltageLockV1Snapshot ReadVoltageLockV1(IntPtr gpu)
    {
        byte[] raw = new byte[780];
        BitConverter.GetBytes(780u | 1u << 16).CopyTo(raw, 0);
        Call(gpu, 0xE440B867, raw);
        var snapshot = new VoltageLockV1Snapshot(raw);
        ValidateVoltageLockV1(snapshot);
        return snapshot;
    }

    internal static VoltageLockV1Snapshot CreateVoltageLockV1Target(VoltageLockV1Snapshot before, uint microvolts)
    {
        if (microvolts == 0) throw new ArgumentOutOfRangeException(nameof(microvolts));
        int entry = ValidateVoltageLockV1(before);
        byte[] target = before.Raw.ToArray();
        BitConverter.GetBytes(3u).CopyTo(target, entry + 8);
        BitConverter.GetBytes(microvolts).CopyTo(target, entry + 16);
        return new(target);
    }

    internal void WriteVoltageLockV1(IntPtr gpu, VoltageLockV1Snapshot expected, VoltageLockV1Snapshot target)
    {
        ValidateVoltageLockV1(expected);
        ValidateVoltageLockV1(target);
        byte[] expectedRaw = expected.Raw.ToArray(), targetRaw = target.Raw.ToArray();
        if (!ReadVoltageLockV1(gpu).Raw.SequenceEqual(expectedRaw))
            throw new InvalidDataException("gpuVoltageLockExternalState");
        Call(gpu, 0x39442CFB, targetRaw.ToArray(), write: true);
        if (!ReadVoltageLockV1(gpu).Raw.SequenceEqual(targetRaw))
            throw new InvalidDataException("gpuVoltageLockReadbackMismatch");
    }

    private static int ValidateVoltageLockV1(VoltageLockV1Snapshot snapshot)
    {
        if (snapshot?.Raw is not { Length: 780 } raw || BitConverter.ToUInt32(raw, 0) != (780u | 1u << 16) ||
            BitConverter.ToUInt32(raw, 8) > 32) throw new InvalidDataException("gpuVoltageLockLayoutUnverified");
        int[] entries = Enumerable.Range(0, checked((int)BitConverter.ToUInt32(raw, 8)))
            .Select(index => 12 + index * 24).Where(offset => BitConverter.ToUInt32(raw, offset) == 6).ToArray();
        if (entries.Length != 1 || BitConverter.ToUInt32(raw, entries[0] + 8) is not (0 or 3) ||
            BitConverter.ToUInt32(raw, entries[0] + 20) != 0)
            throw new InvalidDataException("gpuVoltageLockEntryUnverified");
        return entries[0];
    }
}
