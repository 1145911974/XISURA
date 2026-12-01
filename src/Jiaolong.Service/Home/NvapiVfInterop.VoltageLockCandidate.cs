namespace Jiaolong.Service.Home;

internal sealed partial class NvapiVfInterop
{
    // Independent wire-format implementation. V2 layout is documented in docs/verification/2026-11-11-gpu-voltage-lock-candidate.md.
    // Entry identifiers remain opaque: neither 0 nor 6 is proven to mean the voltage rail on this device.
    internal sealed record VoltageLockCandidateSnapshot(byte[] Raw);

    internal VoltageLockCandidateSnapshot ReadVoltageLockCandidateSnapshot(IntPtr gpu)
    {
        byte[] raw = new byte[780];
        BitConverter.GetBytes(780u | 2u << 16).CopyTo(raw, 0);
        Call(gpu, 0xE440B867, raw);
        var snapshot = new VoltageLockCandidateSnapshot(raw);
        ValidateVoltageLockCandidateSnapshot(snapshot);
        return snapshot;
    }

    internal void SetVoltageLockCandidate(IntPtr gpu, VoltageLockCandidateSnapshot expected, uint entryId,
        uint microvolts, bool riskConfirmed)
    {
        EnsureVoltageLockCandidateTestTransport();
        if (!riskConfirmed) throw new InvalidOperationException("gpuVoltageLockCandidateRiskConfirmationRequired");
        if (microvolts == 0) throw new ArgumentOutOfRangeException(nameof(microvolts), "A zero voltage is not a verified unlock request.");
        ValidateVoltageLockCandidateSnapshot(expected);
        byte[] before = expected.Raw.ToArray(), target = before.ToArray();
        int count = checked((int)BitConverter.ToUInt32(before, 8));
        int entry = Enumerable.Range(0, count).Select(index => 12 + index * 24)
            .SingleOrDefault(offset => BitConverter.ToUInt32(before, offset) == entryId, -1);
        if (entry < 0) throw new InvalidDataException("gpuVoltageLockCandidateEntryMissing");
        if (BitConverter.ToUInt32(before, entry + 8) is not (0 or 3))
            throw new InvalidDataException("gpuVoltageLockCandidateModeUnverified");
        BitConverter.GetBytes(3u).CopyTo(target, entry + 8);
        BitConverter.GetBytes(microvolts).CopyTo(target, entry + 16);
        WriteVoltageLockCandidateSnapshot(gpu, before, target);
    }

    internal void RestoreVoltageLockCandidateSnapshot(IntPtr gpu, VoltageLockCandidateSnapshot original,
        VoltageLockCandidateSnapshot expected)
    {
        EnsureVoltageLockCandidateTestTransport();
        ValidateVoltageLockCandidateSnapshot(original);
        ValidateVoltageLockCandidateSnapshot(expected);
        WriteVoltageLockCandidateSnapshot(gpu, expected.Raw.ToArray(), original.Raw.ToArray());
    }

    private void EnsureVoltageLockCandidateTestTransport()
    {
        // No production call path may write this private protocol before domain, range and session recovery are verified.
        if (gpuCall is null) throw new InvalidOperationException("gpuVoltageLockCandidateHardwareUnverified");
    }

    private void WriteVoltageLockCandidateSnapshot(IntPtr gpu, byte[] expected, byte[] target)
    {
        if (!ReadVoltageLockCandidateSnapshot(gpu).Raw.SequenceEqual(expected))
            throw new InvalidDataException("gpuVoltageLockCandidateExternalState");
        Call(gpu, 0x39442CFB, target.ToArray(), write: true);
        if (!ReadVoltageLockCandidateSnapshot(gpu).Raw.SequenceEqual(target))
            throw new InvalidDataException("gpuVoltageLockCandidateReadbackMismatch");
    }

    private static void ValidateVoltageLockCandidateSnapshot(VoltageLockCandidateSnapshot snapshot)
    {
        if (snapshot?.Raw is not { Length: 780 } raw || BitConverter.ToUInt32(raw, 0) != (780u | 2u << 16) ||
            BitConverter.ToUInt32(raw, 8) > 32)
            throw new InvalidDataException("gpuVoltageLockCandidateLayoutUnverified");
        int count = checked((int)BitConverter.ToUInt32(raw, 8));
        if (Enumerable.Range(0, count).Select(index => BitConverter.ToUInt32(raw, 12 + index * 24)).Distinct().Count() != count)
            throw new InvalidDataException("gpuVoltageLockCandidateAmbiguousEntries");
    }
}
