namespace Jiaolong.Contracts.Models;

public sealed record ClientSessionRecoveryAttachment(Guid AttachmentId, ClientControlSessionHandle OriginalSession);
