using System.Text.Json;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Storage;

namespace Jiaolong.Service.Home;

public sealed record LightingDetachBinding(Guid SessionId, Guid OperationId, string OwnerSid, long HardwareEpoch,
    string DeviceKey, HardwareIdentity Identity, string PlanSha256, KeyboardLightingPlan OriginalTarget);

public sealed class LightingDetachJournal
{
    private sealed record Checkpoint(int SchemaVersion, LightingDetachBinding Binding, string State, KeyboardLightingPlan? Frame);
    private readonly AtomicJsonStore store;
    private readonly Action<string>? fault;
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim gate;
    public LightingDetachJournal(string root) : this(root, null) { }
    internal LightingDetachJournal(string root, Action<string>? fault)
    {
        store = new(root, "lighting-detach.json"); this.fault = fault;
        gate = Gates.GetOrAdd(Path.GetFullPath(store.FilePath), _ => new(1, 1));
    }

    public Task<KeyboardLightingPlan> DetachAsync(WindowsHomeHardwareProvider provider, LightingDetachBinding binding,
        CancellationToken token) => throw new IOException("lightingDetachHardwareAuthorityRequired");

    public Task<KeyboardLightingPlan> DetachBoundAsync(WindowsHomeHardwareProvider provider, LightingDetachBinding binding,
        ControlExecutionCoordinator execution, CancellationToken token) => execution.WithHardwareGateAsync(async () =>
    {
        long epoch = execution.HardwareEpoch;
        var current = await provider.CaptureLightingDetachAuthorityAsync(binding.Identity, binding.DeviceKey, token);
        async Task Verify()
        {
            if (execution.HardwareEpoch != epoch || binding.HardwareEpoch != epoch || !current())
                throw new IOException("lightingDetachHardwareAuthorityChanged");
            await VerifyCaptureAsync(binding, token);
            if (execution.HardwareEpoch != epoch || !current()) throw new IOException("lightingDetachHardwareAuthorityChanged");
        }
        await Verify();
        return await DetachCoreAsync(provider, binding, Verify, token);
    }, token);

    private async Task<KeyboardLightingPlan> DetachCoreAsync(WindowsHomeHardwareProvider provider, LightingDetachBinding binding,
        Func<Task> verifyAuthority, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            if (binding.SessionId == Guid.Empty || binding.OperationId == Guid.Empty || string.IsNullOrWhiteSpace(binding.OwnerSid) ||
                binding.HardwareEpoch <= 0 || !Hash(binding.DeviceKey) || !Hash(binding.PlanSha256) || binding.Identity is null ||
                binding.OriginalTarget is not { Effect: "Gradient" } || !binding.OriginalTarget.IsValid())
                throw new IOException("lightingDetachBindingInvalid");
            Checkpoint? saved;
            if (File.Exists(store.FilePath) && new FileInfo(store.FilePath).Length > 64 * 1024)
                throw new IOException("lightingDetachJournalTooLarge");
            try { saved = await store.ReadAsync<Checkpoint>(token); }
            catch (JsonException error) { throw new IOException("lightingDetachJournalInvalid", error); }
            if (saved is not null && (saved.SchemaVersion != 1 || saved.Binding != binding ||
                saved.State is not ("Prepared" or "Receipt" or "Verified") ||
                (saved.State == "Prepared" ? saved.Frame is not null : saved.Frame is not { Effect: "Fixed" } || !saved.Frame.IsValid())))
                throw new IOException("lightingDetachJournalChanged");
            if (saved?.State == "Prepared") throw new IOException("lightingDetachReceiptMissing");
            if (saved is null)
            {
                await verifyAuthority();
                if (File.Exists(store.FilePath)) throw new IOException("lightingDetachJournalInvalid");
                saved = new(1, binding, "Prepared", null);
                await store.WriteAsync(saved, token);
            }
            var receipt = saved.Frame;
            var frame = await provider.DetachClientLightingDynamicsAsync(binding.OriginalTarget, receipt, observed =>
            {
                fault?.Invoke("beforeReceipt");
                Task.Run(async () =>
                {
                    await verifyAuthority();
                    await EnsureUnchangedAsync(saved, token);
                    await store.WriteAsync(new Checkpoint(1, binding, "Receipt", observed), token);
                }, token).GetAwaiter().GetResult();
                fault?.Invoke("afterReceipt");
            }, token);
            // A second physical read must validate the committed frame, including after a lost acknowledgement.
            await provider.DetachClientLightingDynamicsAsync(binding.OriginalTarget, frame,
                _ => throw new IOException("lightingDetachUnexpectedPublish"), token);
            if (saved.State != "Verified")
            {
                await verifyAuthority();
                await EnsureUnchangedAsync(new(1, binding, "Receipt", frame), token);
                await store.WriteAsync(new Checkpoint(1, binding, "Verified", frame), token);
            }
            await EnsureUnchangedAsync(new(1, binding, "Verified", frame), token);
            await verifyAuthority();
            return frame;
        }
        finally { gate.Release(); }
    }

    private static bool Hash(string value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);

    private async Task VerifyCaptureAsync(LightingDetachBinding binding, CancellationToken token)
    {
        string root = Path.GetDirectoryName(store.FilePath)!;
        var session = await new ClientControlSessionStore(root).ReadAsync(token);
        if (session is not { Phase: ClientControlSessionPhase.Closing } || session.Handle.SessionId != binding.SessionId ||
            session.Handle.HardwareEpoch != binding.HardwareEpoch || session.Handle.DeviceKey != binding.DeviceKey ||
            session.OwnerSid != binding.OwnerSid || session.Identity != binding.Identity)
            throw new IOException("lightingDetachSessionChanged");
        string path = Path.Combine(root, "client-session-recovery.json");
        MachinePaths.EnsureSafeFile(path);
        if (!File.Exists(path) || new FileInfo(path).Length > 2 * 1024 * 1024) throw new IOException("lightingDetachPlanMissing");
        byte[] bytes = await File.ReadAllBytesAsync(path, token);
        if (Convert.ToHexString(SHA256.HashData(bytes)) != binding.PlanSha256) throw new IOException("lightingDetachPlanChanged");
        try
        {
            using var doc = JsonDocument.Parse(bytes);
            var plan = doc.RootElement;
            var steps = plan.GetProperty("steps").EnumerateArray().Where(step => step.GetProperty("key").GetString() == "lighting").ToArray();
            if (plan.GetProperty("sessionId").GetGuid() != binding.SessionId || plan.GetProperty("operationId").GetGuid() != binding.OperationId ||
                steps.Length != 1 || steps[0].GetProperty("target").Deserialize<SettingRequest>(new JsonSerializerOptions(JsonSerializerDefaults.Web)) is not { Intent: SettingIntent.Set, Value: { } target } ||
                target.Deserialize<KeyboardLightingPlan>(new JsonSerializerOptions(JsonSerializerDefaults.Web)) != binding.OriginalTarget)
                throw new IOException("lightingDetachPlanChanged");
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException)
        { throw new IOException("lightingDetachPlanInvalid", error); }
    }

    private async Task EnsureUnchangedAsync(Checkpoint expected, CancellationToken token)
    {
        try
        {
            if (await store.ReadAsync<Checkpoint>(token) != expected) throw new IOException("lightingDetachJournalChanged");
        }
        catch (JsonException error) { throw new IOException("lightingDetachJournalChanged", error); }
    }
}
