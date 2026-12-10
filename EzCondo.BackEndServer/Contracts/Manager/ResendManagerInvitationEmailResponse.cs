using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Managers;

public sealed record ResendManagerInvitationEmailResponse(
	Guid InvitationId,
	Guid UserId,
	Guid TenantId,
	string Email,
	string FullName,
	InvitationStatusEnum InvitationStatus,
	DateTimeOffset? EmailSentAt,
	int EmailSendAttemptCount,
	bool RequiresPasswordChange);