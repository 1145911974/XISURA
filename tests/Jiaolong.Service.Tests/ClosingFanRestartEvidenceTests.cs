using System.Security.Cryptography;
using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class ClosingFanRestartEvidenceTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [TestMethod]
    public void AcceptsOnlyBoundClosingReleaseAndDoesNotChangeUnknownEvidence()
    {
        var f = new Fixture();
        var (evidence, binding) = f.Build();
        var before = evidence.JournalBytes.ToArray();
        Assert.IsTrue(ClosingFanRestartEvidence.IsValid(evidence, binding));
        CollectionAssert.AreEqual(before, evidence.JournalBytes);
        Assert.IsTrue(JsonSerializer.Deserialize<ControlJournalSnapshot>(before, Json)!.Current!.Fields.Values
            .All(field => field.WriteState == ApplyState.Unknown));
    }

    [TestMethod]
    public void RejectsEmptyMalformedDuplicateOrChangedRawEvidence()
    {
        var (e, b) = new Fixture().Build();
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e with { CaptureBytes = [] }, b));
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e with { JournalBytes = "null"u8.ToArray() }, b));
        var changed = e.JournalBytes.Concat(new byte[] { 32 }).ToArray();
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e with { JournalBytes = changed }, b));
        var duplicate = "{\"schemaVersion\":1,\"schemaVersion\":1}"u8.ToArray();
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e with { JournalBytes = duplicate },
            b with { JournalSha256 = Hash(duplicate) }));
    }

    [TestMethod]
    public void RejectsDifferentSessionOperationDeviceOwnerAndBoot()
    {
        var (e, b) = new Fixture().Build();
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e, b with { Handle = b.Handle with { SessionId = Guid.NewGuid() } }));
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e, b with { OperationId = Guid.NewGuid() }));
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e, b with { DeviceKey = "different" }));
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e, b with { OwnerSid = "different" }));
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e, b with { RestartBootUtc = b.Handle.CapturedAtUtc }));
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e, b with { VerifiedAtUtc = b.RestartBootUtc.AddSeconds(-1) }));
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e, b with { VerifiedAtUtc = DateTimeOffset.UtcNow.AddDays(1) }));
    }

    [TestMethod]
    public void RejectsNonClosingNonUnknownExtraFieldsAndDifferentPendingState()
    {
        var f = new Fixture();
        AssertRejected(f with { Session = f.Session with { Phase = ClientControlSessionPhase.Active } });
        var fields = new Dictionary<string, FieldExecutionState>(f.State.Fields);
        fields["fan.cpu"] = fields["fan.cpu"] with { WriteState = ApplyState.Confirmed };
        AssertRejected(f with { State = f.State with { Fields = fields } });
        fields = new(f.State.Fields) { ["gpu.coreOffsetKhz"] = f.State.Fields["fan.cpu"] };
        AssertRejected(f with { State = f.State with { Fields = fields } });
        AssertRejected(f with { MismatchPending = true });
    }

    [TestMethod]
    public void RejectsWrongHistoricalScopeUnsettledLeaseAndOtherRecovery()
    {
        var f = new Fixture();
        var (e, b) = f.Build();
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e, b with
        { PreviousScope = b.PreviousScope with { ClientSessionId = Guid.NewGuid() } }));
        AssertRejected(f with { PriorScope = f.PriorScope with { ClientSessionId = f.Session.Handle.SessionId } });
        AssertRejected(f with { PriorScope = f.PriorScope with { ServiceSessionId = Guid.NewGuid() } });
        AssertRejected(f with { Checkpoint = f.Checkpoint with { MappingLease = f.Checkpoint.MappingLease! with { Restored = false } } });
        AssertRejected(f with { ExtraPending = true });
        AssertRejected(f with { Firmware = new(f.PriorScope, 0, 0, 0, 0, true) });
    }

    private static void AssertRejected(Fixture f)
    {
        var (e, b) = f.Build();
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e, b));
    }

    [TestMethod]
    public void RejectsMissingBindingAndMalformedDocumentsEvenWithMatchingHash()
    {
        var (e, b) = new Fixture().Build();
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(null, b));
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e, null));
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e with { SchemaVersion = 2 }, b));
        Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e with { Decision = "Restored" }, b));
        foreach (var raw in new[] { "null", "{}", "{", "{\"schemaVersion\":1,\"schemaVersion\":1}" })
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(raw);
            Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e with { CaptureBytes = bytes }, b with { CaptureSha256 = Hash(bytes) }));
            Assert.IsFalse(ClosingFanRestartEvidence.IsValid(e with { JournalBytes = bytes }, b with { JournalSha256 = Hash(bytes) }));
        }
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    [TestMethod]
    public void Prior_archive_must_match_the_old_scope_and_the_exact_ec_checkpoint()
    {
        var f = new Fixture();
        var (_, b) = f.Build();
        byte[] Archive(ClientControlSessionSnapshot session, FanEcRecoverySnapshot? ec, string status = "Verified") =>
            JsonSerializer.SerializeToUtf8Bytes(new { session, recovery = new { sessionId = b.PreviousScope.ClientSessionId,
                gpuRecoveryReady = true, steps = new[] { new { key = "fan", status } } }, fanEcRecovery = ec }, Json);
        var previous = f.Session with { Phase = ClientControlSessionPhase.Completed,
            Handle = f.Session.Handle with { SessionId = b.PreviousScope.ClientSessionId } };
        var ec = new FanEcRecoverySnapshot(b.PreviousScope, f.Checkpoint);
        var valid = Archive(previous, ec);
        var (e, bound) = (f with { Session = f.Session with { PreviousCompletedArchiveSha256 = Hash(valid) } }).Build();
        b = bound;
        Assert.IsTrue(ClosingFanRestartEvidence.IsPriorArchiveValid(e, b, valid, Hash(valid)));
        var changed = Archive(previous, ec with { Checkpoint = f.Checkpoint with { Released = true } });
        Assert.IsFalse(ClosingFanRestartEvidence.IsPriorArchiveValid(e, b, changed, Hash(changed)));
        changed = Archive(previous with { OwnerSid = "other" }, ec);
        Assert.IsFalse(ClosingFanRestartEvidence.IsPriorArchiveValid(e, b, changed, Hash(changed)));
        changed = Archive(previous, ec, "Failed");
        Assert.IsFalse(ClosingFanRestartEvidence.IsPriorArchiveValid(e, b, changed, Hash(changed)));
        Assert.IsFalse(ClosingFanRestartEvidence.IsPriorArchiveValid(e, b, valid, new string('0', 64)));
        var (wrongCapture, wrongBinding) = (f with { Session = f.Session with { PreviousCompletedArchiveSha256 = new string('0', 64) } }).Build();
        Assert.IsFalse(ClosingFanRestartEvidence.IsPriorArchiveValid(wrongCapture, wrongBinding, valid, Hash(valid)));
        var decision = ClosingFanRestartDecision.Prepare(e, b, valid, Hash(valid));
        Assert.IsNotNull(decision);
        var original = JsonSerializer.Deserialize<ControlJournalSnapshot>(e.JournalBytes, Json)!;
        var released = decision.Release(original);
        Assert.IsNotNull(released);
        Assert.AreEqual(0, released.Unresolved.Length);
        Assert.AreEqual(0, released.Current!.Fields.Count);
        Assert.IsNull(released.FanEcRecovery);
        CollectionAssert.AreEqual(e.JournalBytes, decision.Evidence.JournalBytes);
        Assert.IsNotNull(decision.Release(released));
        Assert.IsNull(decision.Release(original with { Identity = original.Identity! with { BiosVersion = "changed" } }));
    }

    private sealed record Fixture
    {
        private static readonly DateTimeOffset Captured = DateTimeOffset.Parse("2026-11-12T04:00:00Z");
        public ClientControlSessionSnapshot Session { get; init; }
        public ControlExecutionState State { get; init; }
        public FanEcRecoveryScope PriorScope { get; init; }
        public FanEcRecoveryCheckpoint Checkpoint { get; init; } = new([], [], [], false)
        { Unchanged = true, MappingLease = new(0, 0, [], false, true) { TargetWritesStarted = false } };
        public FanFirmwareRecoverySnapshot? Firmware { get; init; }
        public bool ExtraPending { get; init; }
        public bool MismatchPending { get; init; }
        private Guid Operation { get; } = Guid.NewGuid();

        public Fixture()
        {
            var identity = new HardwareIdentity("MRID6-23", "V35", "7745HX", "4070");
            Session = new(1, Guid.NewGuid(), new(Guid.NewGuid(), 7, "device", Captured), "owner", 1, 123,
                Captured.AddMinutes(-1).UtcDateTime.ToFileTimeUtc(), identity, new(null, null, null, null, false, null))
            { Phase = ClientControlSessionPhase.Closing, BootStartedAtUtc = Captured.AddDays(-1) };
            var fields = new[] { "fan.cpu", "fan.gpu", "fan.fixedRpm", "fan.maximumRpm", "fan.strategy" }
                .ToDictionary(key => key, _ => new FieldExecutionState(Operation, ControlOrigin.ManualLive, null, null, ApplyState.Unknown)
                { ClientSessionId = Session.Handle.SessionId });
            State = new(5, 7, 0, ControlModeId.Gaming, PerformanceMode.Balanced,
                [new(ControlPageId.Fan, null, 0, ApplyState.Unknown, [], [], [], "RollbackFailed")], fields)
            { NativeModeApplyState = ApplyState.Confirmed };
            PriorScope = new(Session.ServiceSessionId, 7, Guid.NewGuid(), Session.OwnerSid, identity);
        }

        public (ClosingFanRestartEvidence, ClosingFanRestartBinding) Build()
        {
            var pending = new UnresolvedControlOperation(Operation, Captured.AddMinutes(1), Session.Identity,
                MismatchPending ? State with { Generation = 999 } : State)
            { OwnerSid = Session.OwnerSid, CommandKind = nameof(ReleaseFanControlCommand) };
            var saved = new ControlJournalSnapshot(1, Session.Identity, PerformanceMode.Balanced, State,
                ExtraPending ? [pending, pending with { OperationId = Guid.NewGuid() }] : [pending])
            {
                CurrentOwnerSid = Session.OwnerSid, FanEcRecovery = new(PriorScope, Checkpoint), FanFirmwareRecovery = Firmware,
                RecoveryScope = new(Session.ServiceSessionId, State.Fields.ToDictionary(pair => pair.Key,
                    _ => new ControlFieldRecoveryScope(Session.OwnerSid, Session.Handle.HardwareEpoch, null, State.Generation)),
                    null, 0, Session.Handle.SessionId)
            };
            var capture = JsonSerializer.SerializeToUtf8Bytes(Session, Json);
            var journal = JsonSerializer.SerializeToUtf8Bytes(saved, Json);
            var boot = Captured.AddDays(1);
            return (new(1, "KeepCurrentWithoutHardwareWritesAfterRestart", capture, journal, boot),
                new(Session.Handle, Session.ServiceSessionId, Session.OwnerSid, Session.Handle.DeviceKey, Session.Identity,
                    Operation, PriorScope, boot, boot.AddMinutes(1), Hash(capture), Hash(journal)));
        }
    }
}
