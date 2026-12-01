using Jiaolong.Contracts.Commands;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class RestrictedOcExitConsentTests
{
    private static CommandResult Applied() => new(Guid.NewGuid(), CommandState.Applied, null, RequiredUserAction.None, null, false);

    [TestMethod]
    public async Task Cancel_leaves_confirmation_and_shutdown_untouched()
    {
        var preview = new RestrictedOcExitPreview(Guid.NewGuid(), false, "Unknown", []);
        var commands = new List<HardwareCommand>();
        var allowed = await RestrictedOcExitConsent.PrepareAsync(false, command =>
        {
            commands.Add(command);
            return Task.FromResult(Applied() with { RestrictedOcExitPreview = preview });
        }, _ => Task.FromResult(false));
        Assert.IsFalse(allowed);
        Assert.AreEqual(1, commands.Count);
        Assert.IsInstanceOfType<InspectRestrictedOcExitCommand>(commands[0]);
    }

    [TestMethod]
    public async Task Explicit_consent_binds_keep_and_challenge_before_shutdown()
    {
        foreach (bool keep in new[] { false, true })
        {
            var preview = new RestrictedOcExitPreview(Guid.NewGuid(), keep, "Unknown", []);
            var commands = new List<HardwareCommand>();
            Assert.IsTrue(await RestrictedOcExitConsent.PrepareAsync(keep, command =>
            {
                commands.Add(command);
                return Task.FromResult(Applied() with { RestrictedOcExitPreview = command is InspectRestrictedOcExitCommand ? preview : null,
                    SubmissionStatus = command is ConfirmRestrictedOcExitCommand ? "RestrictedExitDecisionRecorded" : null });
            }, _ => Task.FromResult(true)));
            Assert.AreEqual(2, commands.Count);
            Assert.AreEqual(new ConfirmRestrictedOcExitCommand(commands[1].OperationId, preview.ChallengeId, keep, true), commands[1]);
        }
    }

    [TestMethod]
    public async Task Only_explicit_no_conflict_bypasses_dialog_and_failed_checks_block()
    {
        Assert.IsTrue(await RestrictedOcExitConsent.PrepareAsync(false,
            _ => Task.FromResult(Applied() with { SubmissionStatus = "RestrictedExitNotRequired" }),
            _ => throw new AssertFailedException("No conflict must not show consent")));
        var preview = new RestrictedOcExitPreview(Guid.NewGuid(), false, "Unknown", []);
        await Assert.ThrowsAsync<InvalidOperationException>(() => RestrictedOcExitConsent.PrepareAsync(false,
            command => Task.FromResult(command is InspectRestrictedOcExitCommand
                ? Applied() with { RestrictedOcExitPreview = preview } : Applied()), _ => Task.FromResult(true)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => RestrictedOcExitConsent.PrepareAsync(false,
            command => Task.FromResult(command is InspectRestrictedOcExitCommand
                ? Applied() with { RestrictedOcExitPreview = preview }
                : Applied() with { State = CommandState.Rejected }), _ => Task.FromResult(true)));
        foreach (var response in new[] { Applied(), Applied() with { State = CommandState.Rejected } })
            await Assert.ThrowsAsync<InvalidOperationException>(() => RestrictedOcExitConsent.PrepareAsync(false,
                _ => Task.FromResult(response), _ => throw new AssertFailedException("Failed inspection must not show consent")));
    }
}
