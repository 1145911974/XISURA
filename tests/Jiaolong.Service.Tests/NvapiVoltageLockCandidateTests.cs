using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class NvapiVoltageLockCandidateTests
{
    private const uint Get = 0xE440B867, Set = 0x39442CFB;

    private static byte[] Table()
    {
        byte[] raw = Enumerable.Range(0, 780).Select(index => (byte)(index * 17)).ToArray();
        BitConverter.GetBytes(780u | 2u << 16).CopyTo(raw, 0);
        BitConverter.GetBytes(2u).CopyTo(raw, 8);
        BitConverter.GetBytes(0u).CopyTo(raw, 12);
        BitConverter.GetBytes(0u).CopyTo(raw, 20);
        BitConverter.GetBytes(0u).CopyTo(raw, 28);
        BitConverter.GetBytes(6u).CopyTo(raw, 36);
        BitConverter.GetBytes(3u).CopyTo(raw, 44);
        BitConverter.GetBytes(900000u).CopyTo(raw, 52);
        return raw;
    }

    [TestMethod]
    public void Voltage_lock_candidate_requests_v2_and_preserves_every_unknown_byte_through_write_and_restore()
    {
        byte[] original = Table(), hardware = original.ToArray();
        var writes = new List<byte[]>();
        using var api = new NvapiVfInterop(id => (_, bytes) =>
        {
            if (id == Get)
            {
                Assert.AreEqual(780, bytes.Length);
                Assert.AreEqual(780u | 2u << 16, BitConverter.ToUInt32(bytes, 0));
                hardware.CopyTo(bytes, 0);
            }
            else if (id == Set) { writes.Add(bytes.ToArray()); hardware = bytes.ToArray(); }
            else Assert.Fail($"Unexpected NVAPI {id:X8}");
            return 0;
        }, () => [(nint)1]);
        var before = api.ReadVoltageLockCandidateSnapshot((nint)1);
        CollectionAssert.AreEqual(original, before.Raw);
        api.SetVoltageLockCandidate((nint)1, before, 6, 975000, riskConfirmed: true);
        byte[] target = original.ToArray();
        BitConverter.GetBytes(975000u).CopyTo(target, 52);
        CollectionAssert.AreEqual(target, writes.Single());
        CollectionAssert.AreEqual(original, before.Raw, "The actual baseline cannot be mutated by target construction");
        var expected = api.ReadVoltageLockCandidateSnapshot((nint)1);
        api.RestoreVoltageLockCandidateSnapshot((nint)1, before, expected);
        CollectionAssert.AreEqual(original, hardware);
        Assert.AreEqual(2, writes.Count);
    }

    [TestMethod]
    public void Voltage_lock_candidate_rejects_unknown_layout_missing_or_ambiguous_entry_and_external_changes_before_setter()
    {
        byte[] hardware = Table();
        int writes = 0;
        using var api = new NvapiVfInterop(id => (_, bytes) =>
        {
            if (id == Get) hardware.CopyTo(bytes, 0);
            else if (id == Set) writes++;
            return 0;
        }, () => [(nint)1]);
        foreach (var invalid in new[] { (Offset: 0, Value: 780u | 1u << 16), (Offset: 8, Value: 33u), (Offset: 36, Value: 0u) })
        {
            hardware = Table(); BitConverter.GetBytes(invalid.Value).CopyTo(hardware, invalid.Offset);
            Assert.ThrowsExactly<InvalidDataException>(() => api.ReadVoltageLockCandidateSnapshot((nint)1));
        }
        hardware = Table();
        var before = api.ReadVoltageLockCandidateSnapshot((nint)1);
        Assert.ThrowsExactly<InvalidOperationException>(() => api.SetVoltageLockCandidate((nint)1, before, 6, 975000, false));
        Assert.ThrowsExactly<InvalidDataException>(() => api.SetVoltageLockCandidate((nint)1, before, 7, 975000, true));
        hardware[400] ^= 1;
        Assert.ThrowsExactly<InvalidDataException>(() => api.SetVoltageLockCandidate((nint)1, before, 6, 975000, true));
        Assert.AreEqual(0, writes);
    }

    [TestMethod]
    public void Voltage_lock_candidate_reports_failed_setter_or_readback_without_forging_success_or_restoring_external_bytes()
    {
        foreach (bool loseReply in new[] { false, true })
        {
            byte[] hardware = Table();
            int writes = 0;
            using var api = new NvapiVfInterop(id => (_, bytes) =>
            {
                if (id == Get) hardware.CopyTo(bytes, 0);
                else if (id == Set)
                {
                    writes++; hardware = bytes.ToArray(); hardware[400] ^= 1;
                    if (loseReply) return -1;
                }
                return 0;
            }, () => [(nint)1]);
            var before = api.ReadVoltageLockCandidateSnapshot((nint)1);
            if (loseReply) Assert.ThrowsExactly<NvapiCallException>(() => api.SetVoltageLockCandidate((nint)1, before, 6, 975000, true));
            else Assert.ThrowsExactly<InvalidDataException>(() => api.SetVoltageLockCandidate((nint)1, before, 6, 975000, true));
            Assert.AreEqual(1, writes, "A candidate transport cannot silently compensate with an unverified original or overwrite an external table change");
            Assert.IsTrue(api.WriteAttempted);
            CollectionAssert.AreEqual(Table(), before.Raw);
        }
    }

    [TestMethod]
    public void Voltage_lock_candidate_never_reaches_the_real_dll_transport()
    {
        using var api = new NvapiVfInterop();
        var snapshot = new NvapiVfInterop.VoltageLockCandidateSnapshot(Table());
        StringAssert.Contains(Assert.ThrowsExactly<InvalidOperationException>(() =>
            api.SetVoltageLockCandidate((nint)1, snapshot, 6, 975000, true)).Message, "HardwareUnverified");
        Assert.ThrowsExactly<InvalidOperationException>(() => api.RestoreVoltageLockCandidateSnapshot((nint)1, snapshot, snapshot));
        Assert.IsFalse(api.WriteAttempted);
    }
}
