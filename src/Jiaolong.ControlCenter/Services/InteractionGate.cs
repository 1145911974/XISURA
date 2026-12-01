using Jiaolong.Contracts.Models;

namespace Jiaolong_ControlCenter.Services;

public enum InteractionGateStatus
{
    Writable,
    Disconnected,
    Connecting,
    RecoveryOnly,
    ReadOnlySession,
    RepairRequired,
    AcPowerRequired,
    CapabilityUnavailable
}

public readonly record struct InteractionGateDecision(
    InteractionGateStatus Status,
    string Message,
    string? SuggestedAction = null)
{
    public bool CanWrite => Status == InteractionGateStatus.Writable;
}

public static class InteractionGate
{
    public static InteractionGateDecision Evaluate(
        HomeSessionStatus? sessionStatus,
        bool isRecoveryOnly,
        CapabilitySnapshot? capabilities,
        string? requiredCapability = null,
        bool requireAcPower = false,
        bool? acPowerConnected = null)
    {
        if (isRecoveryOnly)
            return new(InteractionGateStatus.RecoveryOnly, "当前处于恢复附着只读模式；请先完成或关闭恢复流程后再写入硬件。", "查看恢复状态");

        switch (sessionStatus)
        {
            case null or HomeSessionStatus.Disconnected:
                return new(InteractionGateStatus.Disconnected, "硬件服务当前未连接；将自动尝试重新连接后再应用。", "重新连接服务");
            case HomeSessionStatus.Connecting:
                return new(InteractionGateStatus.Connecting, "正在连接硬件服务，请稍候再试。", "等待连接完成");
            case HomeSessionStatus.RepairRequired:
                return new(InteractionGateStatus.RepairRequired, "此前会话或硬件状态需要恢复确认，当前暂不写入新配置。", "查看恢复记录");
            case HomeSessionStatus.ReadOnly:
                string readOnlyReason = DescribeCapabilityReason(capabilities?.Reason) ?? "控制会话正在同步或存在待确认记录";
                return new(InteractionGateStatus.ReadOnlySession, $"当前连接为只读保护状态（{readOnlyReason}），草稿已保留。", "刷新状态");
        }

        if (requireAcPower && (acPowerConnected ?? capabilities?.IsOnAcPower) is not true)
            return new(InteractionGateStatus.AcPowerRequired, "此项需要接通交流电源（AC）后才能写入硬件；当前修改已保留在界面中。", "请连接电源适配器");

        if (!string.IsNullOrWhiteSpace(requiredCapability) && capabilities is not null && !capabilities.IsAvailable(requiredCapability))
        {
            string? rawReason = capabilities.Items.FirstOrDefault(item => item.Key == requiredCapability)?.Reason ?? capabilities.Reason;
            string reason = DescribeCapabilityReason(rawReason) ?? "当前机型或 BIOS 未开放此控制接口";
            return new(InteractionGateStatus.CapabilityUnavailable, $"当前无法下发到硬件：{reason}。", null);
        }

        return new(InteractionGateStatus.Writable, string.Empty);
    }

    public static string? DescribeCapabilityReason(string? reason) => reason switch
    {
        null or "" => null,
        "clientSessionRecoveryRequired" => "存在待恢复确认的旧控制会话",
        "ocClockFieldSemanticsUncertain" => "全核频率协议语义待确认，暂不发送该寄存器指令",
        "bldingFanMappingNotConfirmed" => "当前 BIOS (V35) EC 风扇映射位未确认",
        "gpuVoltageLockUnverified" => "GPU 电压锁协议在当前设备上尚未完成实机验证",
        "acPowerRequired" => "需要连接交流电源（AC）",
        _ => reason
    };
}
