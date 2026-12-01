using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class NvapiVoltageBoostTests
{
    private const uint Get = 0x9DF23CA1, Set = 0xB9306D9B;

    [TestMethod]
    public void Voltage_boost_preserves_unknown_bytes_and_restores_exact_original_buffer()
    {
        byte[] original = Enumerable.Range(0, 40).Select(i => (byte)i).ToArray();
        BitConverter.GetBytes(40 | 1 << 16).CopyTo(original, 0);
        BitConverter.GetBytes(17u).CopyTo(original, 4);
        byte[] hardware = original.ToArray();
        var writes = new List<byte[]>();
        using var api = new NvapiVfInterop(id => (_, bytes) =>
        {
            if (id == Get) hardware.CopyTo(bytes, 0);
            else if (id == Set) { writes.Add(bytes.ToArray()); hardware = bytes.ToArray(); }
            else Assert.Fail($"Unexpected NVAPI {id:X8}");
            return 0;
        }, () => [(nint)1]);
        var before = api.ReadVoltageBoostSnapshot((nint)1);
        Assert.AreEqual(17u, before.Percent);
        api.SetVoltageBoostPercent((nint)1, before, 23);
        byte[] target = original.ToArray();
        BitConverter.GetBytes(23u).CopyTo(target, 4);
        CollectionAssert.AreEqual(target, writes.Single());
        Assert.AreEqual(23u, api.ReadVoltageBoostSnapshot((nint)1).Percent);
        var expected = api.ReadVoltageBoostSnapshot((nint)1);
        hardware[12] ^= 1;
        Assert.ThrowsExactly<InvalidDataException>(() => api.RestoreVoltageBoostSnapshot((nint)1, before, expected));
        Assert.AreEqual(1, writes.Count, "External changes cannot be overwritten by restoration.");
        hardware[12] ^= 1;
        api.RestoreVoltageBoostSnapshot((nint)1, before, expected);
        CollectionAssert.AreEqual(original, writes.Last());
        CollectionAssert.AreEqual(original, hardware);
        Assert.IsTrue(api.WriteAttempted);
    }

    [TestMethod]
    public void Voltage_boost_rejects_invalid_layout_range_and_write_permission_before_dispatch()
    {
        int writes = 0;
        uint percent = 17, version = 40 | 1u << 16;
        bool allowed = true;
        using var api = new NvapiVfInterop(id => (_, bytes) =>
        {
            if (id == Get) { BitConverter.GetBytes(version).CopyTo(bytes, 0); BitConverter.GetBytes(percent).CopyTo(bytes, 4); }
            else if (id == Set) writes++;
            return 0;
        }, () => [(nint)1], () => allowed, () => true);
        percent = 101;
        Assert.ThrowsExactly<InvalidDataException>(() => api.ReadVoltageBoostSnapshot((nint)1));
        percent = 17; version = 40 | 2u << 16;
        Assert.ThrowsExactly<InvalidDataException>(() => api.ReadVoltageBoostSnapshot((nint)1));
        version = 40 | 1u << 16;
        var before = api.ReadVoltageBoostSnapshot((nint)1);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => api.SetVoltageBoostPercent((nint)1, before, 101));
        allowed = false;
        Assert.ThrowsExactly<IOException>(() => api.SetVoltageBoostPercent((nint)1, before, 20));
        Assert.AreEqual(0, writes);
        Assert.IsFalse(api.WriteAttempted);
        allowed = true;
    }

    [TestMethod]
    public void Voltage_boost_failed_dispatch_or_readback_keeps_write_attempt_evidence_without_blind_rollback()
    {
        foreach (int status in new[] { -1, 0 })
        {
            int writes = 0;
            using var api = new NvapiVfInterop(id => (_, bytes) =>
            {
                if (id == Get) BitConverter.GetBytes(17u).CopyTo(bytes, 4);
                else if (id == Set) { writes++; return status; }
                return 0;
            }, () => [(nint)1]);
            var before = api.ReadVoltageBoostSnapshot((nint)1);
            if (status != 0)
                Assert.ThrowsExactly<NvapiCallException>(() => api.SetVoltageBoostPercent((nint)1, before, 23));
            else
                Assert.ThrowsExactly<InvalidDataException>(() => api.SetVoltageBoostPercent((nint)1, before, 23));
            Assert.AreEqual(1, writes);
            Assert.IsTrue(api.WriteAttempted);
        }
    }
}
