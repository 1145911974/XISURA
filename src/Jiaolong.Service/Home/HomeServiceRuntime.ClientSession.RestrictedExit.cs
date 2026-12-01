using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;

namespace Jiaolong.Service.Home;

public sealed partial class HomeServiceRuntime
{
    private static bool HasOcRetention(ExitPlan plan) => plan.CpuOcRetainedEvidenceSha256 is not null || plan.RestrictedOcDecision is not null;

    // Only the precise interrupted-index condition is eligible; all other corruption still blocks exit.
    private async Task<(string? Digest, RestrictedOcExitEvidence? Decision)> ReadExitOcEvidenceAsync(
        ClientControlSessionSnapshot session, bool keepChanges, CancellationToken token, ExitPlan? plan = null)
    {
        try { return (await CpuOcOwnershipGuard.ReadBlockingOcEvidenceAsync(journal!.RootDirectory, token), null); }
        catch (InvalidDataException error) when (error.Message == "ocEvidenceIndexMismatch")
        {
            var decision = await RestrictedOcExitEvidenceStore.VerifyDecisionAsync(journal!.RootDirectory, session, token);
            if (decision.KeepChanges != keepChanges) throw new InvalidDataException("restrictedExitDecisionChanged");
            var saved = await journal.ReadAsync(token);
            if (saved.Unresolved.Any(item => plan is null || item.OperationId != plan.OperationId ||
                    item.OwnerSid != session.OwnerSid || item.CommandKind != "EndClientControlSession") ||
                saved.Current?.PendingStep is not null ||
                saved.Current?.NativeModeOwnerClientSessionId is not null || lastSubmittedModeClientSessionId is not null ||
                ownedFields.Any(pair => pair.Value.ClientSessionId == session.Handle.SessionId &&
                    pair.Key.StartsWith("performance.", StringComparison.OrdinalIgnoreCase) && !IsWindowsIndexField(pair.Key[12..]) &&
                    !(decision.KeepChanges == false && IsRestrictedOcBlockedField(pair.Key))) ||
                saved.Current?.Fields.Keys.Any(key => key.StartsWith("performance.", StringComparison.OrdinalIgnoreCase) &&
                    !IsWindowsIndexField(key[12..]) && !(decision.KeepChanges == false && IsRestrictedOcBlockedField(key))) == true)
                throw new InvalidDataException("restrictedExitOwnedRecoveryConflict");
            if (plan is not null) VerifyRestrictedOcBlockedOwnership(session, plan, saved);
            return (null, decision);
        }
    }

    private static bool IsRestrictedOcBlockedField(string key) => key is "performance.negativeCurveOptimizer" or "performance.windowsPowerSchemeId";

    private static void VerifyRestrictedOcBlockedOwnership(ClientControlSessionSnapshot session, ExitPlan plan, ControlJournalSnapshot saved)
    {
        var blockedSteps = plan.Steps.Where(step => step.OcBlockedOwnerOperationId is not null).ToArray();
        var owners = saved.Current?.Fields.Where(pair => IsRestrictedOcBlockedField(pair.Key)).ToArray() ?? [];
        if (blockedSteps.Length != owners.Length || blockedSteps.Length > 0 &&
            plan is not { SchemaVersion: 2, KeepChanges: false, RestrictedOcDecision: not null })
            throw new InvalidDataException("restrictedExitBlockedOwnershipChanged");
        foreach (var blocked in blockedSteps)
        {
            var owner = saved.Current?.Fields.GetValueOrDefault(blocked.Key);
            var scope = saved.RecoveryScope?.Fields.GetValueOrDefault(blocked.Key);
            if (!IsRestrictedOcBlockedField(blocked.Key) || blocked.Status != "Blocked" || owner is null || scope is null ||
                owner.ClientSessionId != session.Handle.SessionId || owner.OwnerOperationId != blocked.OcBlockedOwnerOperationId ||
                scope.OwnerSid != session.OwnerSid || scope.HardwareEpoch != session.Handle.HardwareEpoch || scope != blocked.OcBlockedOwnerScope ||
                !ExitSame(owner.LastWritten, blocked.Expected) ||
                !(owner.LastWrittenDetails is null ? blocked.ExpectedDetails is null : SameRestoration(owner.LastWrittenDetails, blocked.ExpectedDetails)))
                throw new InvalidDataException("restrictedExitBlockedOwnershipChanged");
        }
    }
}
