using System.Text.Json;
using Jiaolong.Contracts.Commands;
using Jiaolong.Contracts.Protocol;

namespace Jiaolong.Contracts.Tests;

[TestClass]
public sealed class RestrictedOcExitPreviewContractTests
{
    [TestMethod]
    public void Restricted_exit_preview_command_and_response_round_trip()
    {
        foreach (bool keep in new[] { false, true })
        {
            HardwareCommand command = new InspectRestrictedOcExitCommand(Guid.NewGuid(), keep) { ClientSessionId = Guid.NewGuid() };
            Assert.AreEqual(command, JsonSerializer.Deserialize(JsonSerializer.Serialize(command,
                ProtocolJsonContext.Default.HardwareCommand), ProtocolJsonContext.Default.HardwareCommand));
            HardwareCommand confirmation = new ConfirmRestrictedOcExitCommand(Guid.NewGuid(), Guid.NewGuid(), keep, true)
                { ClientSessionId = command.ClientSessionId };
            Assert.AreEqual(confirmation, JsonSerializer.Deserialize(JsonSerializer.Serialize(confirmation,
                ProtocolJsonContext.Default.HardwareCommand), ProtocolJsonContext.Default.HardwareCommand));
            Assert.IsNull(CommandValidation.Validate(confirmation));
            Assert.IsNotNull(CommandValidation.Validate(((ConfirmRestrictedOcExitCommand)confirmation) with { RiskConfirmed = false }));
            var preview = new RestrictedOcExitPreview(Guid.NewGuid(), keep, "Unknown",
                [new("oc-evidence/a.json", 4, new string('A', 64))]);
            var restored = JsonSerializer.Deserialize(JsonSerializer.Serialize(preview,
                ProtocolJsonContext.Default.RestrictedOcExitPreview), ProtocolJsonContext.Default.RestrictedOcExitPreview)!;
            Assert.AreEqual(preview.ChallengeId, restored.ChallengeId);
            Assert.AreEqual(keep, restored.KeepChanges);
            CollectionAssert.AreEqual(preview.Files, restored.Files);
        }
    }
}
