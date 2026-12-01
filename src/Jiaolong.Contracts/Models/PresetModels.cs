using System.Text.Json;
using System.Text.Json.Serialization;
using Jiaolong.Contracts.Commands;

namespace Jiaolong.Contracts.Models;

[JsonConverter(typeof(LowerCamelEnumConverter<ControlModeId>))]
public enum ControlModeId
{
    Office,
    Gaming,
    Turbo,
    Custom1,
    Custom2,
    Custom3
}

[JsonConverter(typeof(LowerCamelEnumConverter<ControlPageId>))]
public enum ControlPageId
{
    Performance,
    Gpu,
    Fan,
    Lighting
}

public readonly record struct PresetKey(ControlModeId Mode, int Slot)
{
    public static IReadOnlyList<PresetKey> All { get; } = CreateAll();

    public static PresetKey Create(ControlModeId mode, int slot)
    {
        if (!Enum.IsDefined(mode))
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "未知的控制模式。");
        if (slot is < 1 or > 3)
            throw new ArgumentOutOfRangeException(nameof(slot), slot, "预设槽位必须为 1、2 或 3。");

        return new PresetKey(mode, slot);
    }

    private static IReadOnlyList<PresetKey> CreateAll() =>
        Enum.GetValues<ControlModeId>()
            .SelectMany(mode => Enumerable.Range(1, 3).Select(slot => new PresetKey(mode, slot)))
            .ToArray();
}

[JsonConverter(typeof(LowerCamelEnumConverter<CpuUnverifiedSubmissionField>))]
public enum CpuUnverifiedSubmissionField
{
    OemTemperatureLimitC,
    OemSplWatts,
    OemSpptWatts,
    SmuStapmMilliwatts,
    SmuFastPptMilliwatts,
    SmuSlowPptMilliwatts,
    SmuVrmMilliamps,
    SmuRsmuTemperatureC
}

// Saved input only: units are integer W (OEM), mW/mA (SMU), or °C as named by Field.
// This carries neither a write intent nor risk confirmation or evidence of effective state.
public sealed record CpuUnverifiedSubmission(CpuUnverifiedSubmissionField Field, int Value);

public sealed record PagePresetEnvelope(
    int SchemaVersion,
    ControlPageId Page,
    PresetKey Key,
    string DisplayName,
    JsonElement Payload,
    DateTimeOffset SavedAtUtc)
{
    public const int CurrentSchemaVersion = 4;
    public string FactoryRevision { get; init; } = "";
    // Unversioned input has unknown provenance and must never be treated as factory data.
    public bool UserModified { get; init; } = true;
    public long Revision { get; init; }
    public Dictionary<string, SettingRequest> Settings { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CpuUnverifiedSubmission>? CpuUnverifiedSubmissions { get; init; }
}
