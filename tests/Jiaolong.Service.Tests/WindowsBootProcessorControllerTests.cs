using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Contracts.Protocol;
using Jiaolong.Service.Home;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class WindowsBootProcessorControllerTests
{
    private const string SampleDefaultBcd = """
        Windows 启动加载器
        -------------------
        identifier              {current}
        device                  partition=C:
        osdevice                partition=C:
        systemroot              \Windows
        """;

    private const string SampleLimitedBcd = """
        Windows Boot Loader
        -------------------
        identifier              {current}
        device                  partition=C:
        numproc                 8
        systemroot              \Windows
        """;

    [TestMethod]
    public void Parse_numproc_handles_present_and_absent_bcd_entries()
    {
        Assert.IsNull(WindowsBootProcessorController.ParseNumProc(SampleDefaultBcd));
        Assert.AreEqual(8, WindowsBootProcessorController.ParseNumProc(SampleLimitedBcd));
    }

    [TestMethod]
    public void Apply_and_restore_limit_verifies_readback_and_rejects_out_of_range()
    {
        int? stored = null;
        var calls = new List<string>();
        var controller = new WindowsBootProcessorController(
            runner: args =>
            {
                calls.Add(string.Join(' ', args));
                if (args is ["/enum", "{current}"])
                    return (0, stored is int n ? SampleDefaultBcd + $"\nnumproc                 {n}\n" : SampleDefaultBcd);
                if (args is ["/set", "{current}", "numproc", var raw])
                {
                    stored = int.Parse(raw);
                    return (0, "操作成功完成。");
                }
                if (args is ["/deletevalue", "{current}", "numproc"])
                {
                    stored = null;
                    return (0, "操作成功完成。");
                }
                return (1, "unexpected");
            },
            readInstalledLogicalProcessors: () => 16);

        Assert.AreEqual(16, controller.InstalledLogicalProcessors);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => controller.ApplyLimit(0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => controller.ApplyLimit(17));

        var applied = controller.ApplyLimit(8);
        Assert.IsTrue(applied.Changed);
        Assert.AreEqual(8, applied.AppliedLimit);

        var idempotent = controller.ApplyLimit(8);
        Assert.IsFalse(idempotent.Changed);

        var restored = controller.ApplyLimit(null);
        Assert.IsTrue(restored.Changed);
        Assert.IsNull(restored.AppliedLimit);
    }

    [TestMethod]
    public void Boot_processor_command_roundtrips_through_protocol_json_and_validates()
    {
        HardwareCommand cmd = new SetBootProcessorLimitCommand(Guid.NewGuid(), 12, RiskConfirmed: true);
        string json = JsonSerializer.Serialize(cmd, ProtocolJsonContext.Default.HardwareCommand);
        var roundtripped = JsonSerializer.Deserialize(json, ProtocolJsonContext.Default.HardwareCommand) as SetBootProcessorLimitCommand;
        Assert.IsNotNull(roundtripped);
        Assert.AreEqual(12, roundtripped.LogicalProcessors);
        Assert.IsNull(CommandValidation.Validate(roundtripped));
        Assert.IsNotNull(CommandValidation.Validate(roundtripped with { RiskConfirmed = false }));
        Assert.IsNotNull(CommandValidation.Validate(roundtripped with { LogicalProcessors = 0 }));
    }

    [TestMethod]
    public void Field_capabilities_exposes_boot_processor_limit_with_logical_core_bounds()
    {
        var provider = (WindowsHomeHardwareProvider)RuntimeHelpers.GetUninitializedObject(typeof(WindowsHomeHardwareProvider));
        CapabilityDescriptor[] items = [new("cpuTuning", CapabilityState.Available, null)];
        var cpu = new CpuTuningState(95, 65, 75, 4700, true, 8, Guid.Empty, -10, "hardwareReadback")
        {
            InstalledLogicalProcessors = 16,
            BootProcessorLimit = 8
        };
        var method = typeof(WindowsHomeHardwareProvider).GetMethod("CreateFieldCapabilities", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var fields = (FieldCapability[])method.Invoke(provider, [items, cpu, (bool?)false])!;

        var bootField = fields.SingleOrDefault(item => item.Key == "bootProcessorLimit");
        Assert.IsNotNull(bootField);
        Assert.IsTrue(bootField.Readable);
        Assert.IsTrue(bootField.Writable);
        Assert.AreEqual(1d, bootField.Minimum);
        Assert.AreEqual(16d, bootField.Maximum);
        Assert.AreEqual("线程", bootField.Unit);
        Assert.AreEqual("windowsBcdEdit", bootField.Source);
        Assert.AreEqual("cpuTuning", HomeCapabilityCatalog.RequiredCapability(new SetBootProcessorLimitCommand(Guid.NewGuid(), 8, true)));
    }
}
