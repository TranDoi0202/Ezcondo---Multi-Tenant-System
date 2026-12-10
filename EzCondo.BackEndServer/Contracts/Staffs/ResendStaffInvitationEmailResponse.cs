using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Staff;

public sealed record ResendStaffInvitationEmailResponse(
	Guid InvitationId,
	Guid UserId,
	Guid TenantId,
	string Email,
	string FullName,
	InvitationStatusEnum InvitationStatus,
	DateTimeOffset? EmailSentAt,
	int EmailSendAttemptCount,
	bool RequiresPasswordChange);