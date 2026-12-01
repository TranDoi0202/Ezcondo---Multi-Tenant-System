using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.AccountInvitations
{
	public sealed record AccountInvitationResponse
	(
		Guid InvitationId,
		Guid TenantId,
		Guid TargetUserId,
		Guid TargetRoleId,
		string TargetRoleCode,
		string Email,
		string FullName,
		InvitationStatusEnum Status,
		DateTimeOffset ExpiresAt,
		DateTimeOffset? EmailSentAt,
		int EmailSendAttemptCount,
		Guid? ApartmentId,
		Guid? ContractId);
}
