using System.Security.Cryptography;
using System.Text.Json;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;

if (args.Length != 1 || !Path.IsPathFullyQualified(args[0]) || !Directory.Exists(args[0]))
{
    Console.Error.WriteLine("Usage: Jiaolong.PresetAudit <absolute existing local config directory>");
    return 2;
}

var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var files = new Dictionary<string, string>();
var errors = new List<string>();
var migrations = new List<object>();
int storedCount = 0, defaultCount = 0, legacyCount = 0, modifiedCount = 0, preservedModifiedCount = 0;

foreach (var page in Enum.GetValues<ControlPageId>())
{
    var path = Path.Combine(args[0], $"control-presets-{page.ToString().ToLowerInvariant()}.json");
    if (!File.Exists(path)) { errors.Add($"Missing installed catalog: {page}"); continue; }
    var bytes = await File.ReadAllBytesAsync(path);
    files[path] = Convert.ToHexString(SHA256.HashData(bytes));
    using var document = JsonDocument.Parse(bytes);
    if (document.RootElement.ValueKind != JsonValueKind.Object)
    { errors.Add($"Invalid catalog root: {page}"); continue; }
    var stored = document.RootElement.EnumerateObject().ToDictionary(property => property.Name, property => property.Value.Clone());
    foreach (var key in PresetKey.All)
    {
        var storageKey = $"{key.Mode}:{key.Slot}";
        PagePresetEnvelope resolved;
        if (stored.TryGetValue(storageKey, out var raw))
        {
            storedCount++;
            try
            {
                var original = raw.Deserialize<PagePresetEnvelope>(options) ?? throw new JsonException("Missing preset");
                var initial = PresetValidation.Validate(original);
                if (original.Page != page || original.Key != key || !initial.IsValid)
                    throw new InvalidDataException(string.Join("; ", initial.Errors.Prepend("Identity or payload invalid")));
                resolved = DefaultControlPresets.Complete(original, resolveFactory: true);
                if (original.SchemaVersion < PagePresetEnvelope.CurrentSchemaVersion) legacyCount++;
                if (original.UserModified)
                {
                    modifiedCount++;
                    bool preserved = resolved.UserModified && resolved.DisplayName == original.DisplayName &&
                        resolved.SavedAtUtc == original.SavedAtUtc && resolved.Revision >= original.Revision &&
                        original.Payload.EnumerateObject().All(property =>
                            resolved.Payload.TryGetProperty(property.Name, out var value) && JsonElement.DeepEquals(property.Value, value)) &&
                        original.Settings.All(setting => resolved.Settings.TryGetValue(setting.Key, out var value) &&
                            JsonElement.DeepEquals(JsonSerializer.SerializeToElement(setting.Value, options),
                                JsonSerializer.SerializeToElement(value, options)));
                    if (preserved) preservedModifiedCount++;
                    else errors.Add($"Modified preset changed during migration: {page}/{storageKey}");
                }
                if (original.SchemaVersion != resolved.SchemaVersion || original.UserModified != resolved.UserModified)
                    migrations.Add(new { page, key = storageKey, fromSchema = original.SchemaVersion,
                        toSchema = resolved.SchemaVersion, fromModified = original.UserModified, toModified = resolved.UserModified });
            }
            catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException or InvalidOperationException)
            { errors.Add($"{page}/{storageKey}: {error.Message}"); continue; }
        }
        else
        {
            defaultCount++;
            resolved = DefaultControlPresets.Create(page, key);
        }
        var validation = PresetValidation.Validate(resolved);
        if (!validation.IsValid) errors.Add($"{page}/{storageKey} after load: {string.Join("; ", validation.Errors)}");
    }
    foreach (var extra in stored.Keys.Except(PresetKey.All.Select(key => $"{key.Mode}:{key.Slot}")))
        errors.Add($"Unknown stored key: {page}/{extra}");
}

foreach (var (path, originalHash) in files)
    if (Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path))) != originalHash)
        errors.Add($"Source changed during audit: {Path.GetFileName(path)}");

Console.WriteLine(JsonSerializer.Serialize(new
{
    capturedAtUtc = DateTimeOffset.UtcNow,
    sourceFiles = files.Select(item => new { name = Path.GetFileName(item.Key), sha256 = item.Value }),
    expected = 72, storedCount, defaultCount, legacyCount, modifiedCount, preservedModifiedCount,
    migrationChanges = migrations, errors
}, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true }));
return errors.Count == 0 && storedCount + defaultCount == 72 ? 0 : 1;
