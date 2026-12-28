using Jiaolong.Hardware.Mechrevo.Telemetry;
using Jiaolong.Hardware.Mechrevo.Wmi;

namespace Jiaolong.Hardware.Tests;

[TestClass]
public sealed class NvidiaSmiReaderTests
{
    [TestMethod]
    public void Valid_nvidia_output_is_culture_invariant()
    {
        Assert.IsTrue(NvidiaSmiParser.TryParse("42.0, 78, 2200", out var value));
        Assert.AreEqual(42.0, value.TemperatureC);
        Assert.AreEqual(78, value.UtilizationPercent);
        Assert.AreEqual(2200, value.PowerWatts);
    }

    [TestMethod]
    public void Driver_event_reasons_and_fractional_power_are_parsed_without_guessing()
    {
        const string idle = "53, 8, 17.96, P0, Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active";
        Assert.IsTrue(NvidiaSmiParser.TryParse(idle, out var reading));
        Assert.AreEqual(18, reading.PowerWatts);
        Assert.AreEqual("P0", reading.PerformanceState);
        Assert.AreEqual("GPU 空闲", reading.PerformanceLimitReason);

        const string powerLimited = "53, 80, 108.17, P2, Not Active, Not Active, Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active";
        Assert.IsTrue(NvidiaSmiParser.TryParse(powerLimited, out reading));
        Assert.AreEqual("功耗限制", reading.PerformanceLimitReason);
        Assert.AreEqual(108, reading.PowerWatts);
    }

    [TestMethod]
    public void Driver_power_ceiling_is_read_without_treating_it_as_a_writable_request()
    {
        const string output = "53, 8, 17.96, P0, Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, 128.91, 140.00";
        Assert.IsTrue(NvidiaSmiParser.TryParse(output, out var reading));
        Assert.AreEqual(128.91, reading.EnforcedPowerLimitWatts);
        Assert.AreEqual(140.00, reading.MaximumPowerLimitWatts);
        Assert.AreEqual("GPU 空闲", reading.PerformanceLimitReason);
    }

    [TestMethod]
    public void Identity_query_selects_matching_adapter_and_preserves_raw_power()
    {
        var reasons = Enumerable.Repeat("Not Active", 10).ToArray();
        var other = string.Join(", ", new[] { "NVIDIA GeForce RTX 3060", "GPU-other", "40", "0", "25", "P8" }.Concat(reasons).Append("115").Append("125"));
        var target = string.Join(", ", new[] { "NVIDIA GeForce RTX 4060 Laptop GPU", "GPU-target", "53", "0", "590.4", "P0" }.Concat(reasons).Append("130").Append("140"));

        Assert.IsTrue(NvidiaSmiParser.TryParse($"{other}\r\n{target}", out var reading, "NVIDIA GeForce RTX 4060 Laptop GPU"));
        Assert.AreEqual("GPU-target", reading.AdapterUuid);
        Assert.AreEqual(590.4, reading.RawPowerWatts);
        Assert.AreEqual(140.0, reading.MaximumPowerLimitWatts);
        Assert.IsFalse(NvidiaSmiParser.TryParse($"{target}\r\n{target}", out _, "NVIDIA GeForce RTX 4060 Laptop GPU"));
    }

    [TestMethod]
    public async Task Unsupported_extended_fields_fall_back_to_basic_telemetry()
    {
        var queries = new List<string>();
        var reader = new NvidiaSmiReader(outputProvider: (query, _) =>
        {
            queries.Add(query);
            return Task.FromResult<string?>(queries.Count == 1
                ? null
                : "53, 8, 17.96, P0, Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active");
        });

        var reading = await reader.ReadAsync(CancellationToken.None);

        Assert.AreEqual(2, queries.Count);
        Assert.AreEqual(18, reading.PowerWatts);
        Assert.IsNull(reading.EnforcedPowerLimitWatts);
    }

    [TestMethod]
    public void Real_eight_reason_identity_output_parses_pstate_reasons_and_power_limits()
    {
        const string output = "NVIDIA GeForce RTX 4070 Laptop GPU, GPU-603acbd9-0000-0000-0000-000000000000, 44, 39, 11.84, P4, Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, Not Active, 118.06, 140.00";
        Assert.IsTrue(NvidiaSmiParser.TryParse(output, out var reading, "NVIDIA GeForce RTX 4070 Laptop GPU"));
        Assert.AreEqual("GPU-603acbd9-0000-0000-0000-000000000000", reading.AdapterUuid);
        Assert.AreEqual(44.0, reading.TemperatureC);
        Assert.AreEqual(39, reading.UtilizationPercent);
        Assert.AreEqual(12, reading.PowerWatts);
        Assert.AreEqual(11.84, reading.RawPowerWatts);
        Assert.AreEqual("P4", reading.PerformanceState);
        Assert.AreEqual("GPU 空闲", reading.PerformanceLimitReason);
        Assert.AreEqual(118.06, reading.EnforcedPowerLimitWatts);
        Assert.AreEqual(140.00, reading.MaximumPowerLimitWatts);
    }

    [TestMethod]
    public void Real_eight_reason_basic_output_parses_without_power_limits()
    {
        const string withIdentity = "NVIDIA GeForce RTX 4070 Laptop GPU, GPU-id, 65, 92, 105.4, P0, Not Active, Not Active, Active, Not Active, Not Active, Not Active, Not Active, Not Active";
        Assert.IsTrue(NvidiaSmiParser.TryParse(withIdentity, out var reading, "NVIDIA GeForce RTX 4070 Laptop GPU"));
        Assert.AreEqual("P0", reading.PerformanceState);
        Assert.AreEqual("功耗限制", reading.PerformanceLimitReason);
        Assert.IsNull(reading.EnforcedPowerLimitWatts);
        Assert.IsNull(reading.MaximumPowerLimitWatts);

        const string noIdentity = "78, 85, 112.1, P2, Not Active, Not Active, Not Active, Not Active, Active, Not Active, Not Active, Not Active";
        Assert.IsTrue(NvidiaSmiParser.TryParse(noIdentity, out var noIdReading));
        Assert.AreEqual("P2", noIdReading.PerformanceState);
        Assert.AreEqual("硬件过热", noIdReading.PerformanceLimitReason);
        Assert.IsNull(noIdReading.EnforcedPowerLimitWatts);
        Assert.IsNull(noIdReading.MaximumPowerLimitWatts);
    }

    [TestMethod]
    public async Task Reader_queries_do_not_request_unsupported_board_limit_or_reliability_fields()
    {
        var queries = new List<string>();
        var reader = new NvidiaSmiReader(outputProvider: (query, _) =>
        {
            queries.Add(query);
            return Task.FromResult<string?>(null);
        });

        var reading = await reader.ReadAsync(CancellationToken.None);

        Assert.AreEqual(DataQuality.Unknown, reading.Quality);
        Assert.AreEqual(2, queries.Count);
        foreach (var query in queries)
        {
            Assert.IsFalse(query.Contains("board_limit", StringComparison.OrdinalIgnoreCase), query);
            Assert.IsFalse(query.Contains("reliability", StringComparison.OrdinalIgnoreCase), query);
        }
    }

    [TestMethod]
    public void Malformed_nvidia_output_is_unknown()
    {
        Assert.IsFalse(NvidiaSmiParser.TryParse("N/A, [malformed]", out var value));
        Assert.AreEqual(DataQuality.Unknown, value.Quality);
    }

    [TestMethod]
    public void Out_of_range_nvidia_output_is_rejected()
    {
        Assert.IsFalse(NvidiaSmiParser.TryParse("999999999999", out var value));
        Assert.AreEqual(DataQuality.Unknown, value.Quality);
    }
}
