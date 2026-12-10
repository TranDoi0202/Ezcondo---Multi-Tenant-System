using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Staff;

public sealed record StaffProfileResponse(
	Guid InvitationId,
	Guid UserId,
	Guid TenantId,
	string Email,
	string FullName,
	UserStatusEnum UserStatus,
	StaffStatusEnum StaffStatus,
	decimal MonthlyBaseSalary,
	int StandardWorkingDays,
	decimal StandardDailySalary,
	InvitationStatusEnum InvitationStatus,
	DateTimeOffset? EmailSentAt,
	bool RequiresPasswordChange,
	string? AvatarUrl = null);
