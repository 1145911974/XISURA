using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Errors;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

public sealed partial class HomeControlSessionTests
{
    [TestMethod]
    public async Task Oem_submission_preserves_service_result_when_next_read_fails()
    {
        foreach (bool unknown in new[] { false, true })
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            string name = "Xisura-oem-result-" + Guid.NewGuid().ToString("N");
            int submitted = 0;
            await using var server = new ReconnectServer(name, CreateState(PerformanceMode.Turbo));
            server.CommandResultFactory = command =>
            {
                Interlocked.Exchange(ref submitted, 1);
                return new(command.OperationId, unknown ? CommandState.RecoveryRequired : CommandState.Applied,
                    null, RequiredUserAction.None, unknown ? ServiceError.Create(ErrorCode.HardwareWriteFailed, command.OperationId, false) : null, false)
                { Mutation = unknown ? HardwareMutation.Unknown : HardwareMutation.Changed, SubmissionStatus = unknown ? "Unknown" : "SubmittedUnverified", RestorationStatus = "Unavailable" };
            };
            server.BeforeResponseAsync = (request, _) => Task.FromResult(
                request.Operation != "getDeviceState" || Volatile.Read(ref submitted) == 0);
            using var paths = new ManagedSessionTestPaths();
            await using var session = new HomeControlSession(new ControlCenterClient(name), new RecordingRadioController(),
                new AppliedConfigurationRestore(paths), new DeviceSchedulingBaselineStore(paths), manageClientSession: true);
            await session.StartAsync(deadline.Token);
            var command = new SubmitCpuOemLimitCommand(Guid.NewGuid(), CpuOemLimitField.SplWatts, 55, true);
            var result = await session.ExecuteAsync(command, deadline.Token);
            Assert.AreEqual(unknown ? "Unknown" : "SubmittedUnverified", result.SubmissionStatus);
            Assert.AreEqual(unknown ? HardwareMutation.Unknown : HardwareMutation.Changed, result.Mutation);
            Assert.AreEqual("Unavailable", result.RestorationStatus);
            Assert.AreEqual(1, server.Commands.Count(c => c is SubmitCpuOemLimitCommand));
        }
    }
}
