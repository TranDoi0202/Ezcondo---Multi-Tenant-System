using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Managers;

public sealed record ManagerProfileResponse(
	Guid InvitationId,
	Guid UserId,
	Guid TenantId,
	string Email,
	string FullName,
	UserStatusEnum UserStatus,
	StaffStatusEnum StaffStatus,
	InvitationStatusEnum InvitationStatus,
	DateTimeOffset? EmailSentAt,
	bool RequiresPasswordChange,
	string? AvatarUrl = null);
