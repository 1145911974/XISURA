using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong.Service.Home;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class FanMappingRuntimeTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Runtime_preserves_mapping_rejection_and_cleanup_recovery(bool cleanupFails)
    {
        var provider = new MappingFailureProvider(cleanupFails);
        var runtime = new HomeServiceRuntime(provider);
        await runtime.InitializeAsync(CancellationToken.None);
        var operation = Guid.NewGuid();
        var command = new SetFanControlCommand(operation,
            new FanControlPlan([new(40, 60), new(95, 100)]) { Strategy = "Fixed", FixedRpm = 3000 }, true);

        var result = await runtime.ExecuteAsync(command, CancellationToken.None);

        Assert.AreEqual(1, provider.Writes, "The request must reach the provider rather than fail runtime admission.");
        Assert.AreEqual(operation, result.OperationId);
        Assert.AreEqual(operation, result.Error!.CorrelationId);
        Assert.AreEqual(cleanupFails ? CommandState.RecoveryRequired : CommandState.Rejected, result.State);
        Assert.AreEqual(cleanupFails ? ErrorCode.RollbackFailed : ErrorCode.HardwareWriteFailed, result.Error.Code);
        Assert.AreEqual(HardwareMutation.Unknown, result.Mutation);
        Assert.AreEqual(cleanupFails ? null : "bldingFanMappingNotConfirmed", result.Error.Details.GetValueOrDefault("reason"));
        Assert.AreEqual(provider.Reply!.Error!.MessageKey, result.Error.MessageKey);
        Assert.AreEqual(provider.Reply.RequiredAction, result.RequiredAction);
    }

    [TestMethod]
    public async Task Unchanged_mapping_rejection_clears_unresolved_journal_and_allows_subsequent_controls()
    {
        string root = Path.Combine(Path.GetTempPath(), "JiaolongFanMappingNoMutationTests", Guid.NewGuid().ToString("N"));
        try
        {
            var provider = new MappingFailureProvider(cleanupFails: false) { OverrideMutation = HardwareMutation.NoMutation };
            var runtime = new HomeServiceRuntime(provider, journal: new ControlExecutionJournal(root));
            await runtime.InitializeAsync(CancellationToken.None);
            var operation = Guid.NewGuid();
            var command = new SetFanControlCommand(operation,
                new FanControlPlan([new(40, 60), new(95, 100)]) { Strategy = "Fixed", FixedRpm = 3000 }, true);

            var result = await runtime.ExecuteAsync(command, CancellationToken.None);
            Assert.AreEqual(CommandState.Rejected, result.State);
            Assert.AreEqual(HardwareMutation.NoMutation, result.Mutation);
            Assert.AreEqual("bldingFanMappingNotConfirmed", result.Error!.Details.GetValueOrDefault("reason"));
            Assert.AreEqual(0, (await runtime.ReadUnresolvedOperationsAsync(CancellationToken.None)).Length);

            var nextResult = await runtime.ExecuteAsync(new SetLidLogoCommand(Guid.NewGuid(), true), CancellationToken.None);
            Assert.AreEqual(CommandState.Applied, nextResult.State);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private sealed class MappingFailureProvider(bool cleanupFails) : IHomeHardwareProvider
    {
        public HardwareMutation OverrideMutation { get; init; } = HardwareMutation.Unknown;
        public int Writes { get; private set; }
        public CommandResult? Reply { get; private set; }
        private static readonly HomeControlState Controls = new(PerformanceMode.Balanced, false, []);
        private static readonly HomeHardwareState State = new(
            new CapabilitySnapshot([new("fanControl", CapabilityState.Available, null), new("quickSetting:lidLogo", CapabilityState.Available, null)])
            {
                Fields = new[] { "strategy", "fixedRpm", "maximumRpm", "cpu", "gpu", "shared", "isShared", "strongCooling", "logo" }
                    .Select(key => new FieldCapability(key, CapabilityState.Available, true, true,
                        null, null, null, "", "fake", "PreservesSelectedMode", DateTimeOffset.UtcNow, 0)).ToArray()
            }, DeviceSupportState.Ready, null, new("board", "bios", "cpu", "gpu"), null) { Controls = Controls };

        public Task<HomeHardwareState> DiagnoseAsync(CancellationToken token) => Task.FromResult(State);
        public Task<HomeHardwareState> ReinitializeAsync(CancellationToken token) => Task.FromResult(State);
        public Task<HomeControlState> ReadControlsAsync(CancellationToken token) => Task.FromResult(Controls);
        public Task<HardwareSnapshot> ReadTelemetryAsync(CancellationToken token) =>
            Task.FromResult(new HardwareSnapshot(DateTimeOffset.UtcNow, "normal", 50, 20, 2400, 40));

        public Task<CommandResult> ExecuteAsync(HardwareCommand command, CancellationToken token)
        {
            if (command is SetLidLogoCommand)
            {
                Reply = new(command.OperationId, CommandState.Applied, null, RequiredUserAction.None, null, false)
                { Mutation = HardwareMutation.Changed };
                return Task.FromResult(Reply);
            }
            Writes++;
            var error = ServiceError.Create(cleanupFails ? ErrorCode.RollbackFailed : ErrorCode.HardwareWriteFailed,
                command.OperationId, false);
            if (!cleanupFails) error.Details["reason"] = "bldingFanMappingNotConfirmed";
            Reply = new(command.OperationId, cleanupFails ? CommandState.RecoveryRequired : CommandState.Rejected,
                null, RequiredUserAction.None, error, false)
            { Mutation = cleanupFails ? HardwareMutation.Unknown : OverrideMutation };
            return Task.FromResult(Reply);
        }
    }
}
