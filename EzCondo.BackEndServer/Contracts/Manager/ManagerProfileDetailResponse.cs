using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Managers
{
	/// <summary>
	/// Thông tin chi tiết quản lý mà Chủ chung cư được phép xem.
	/// Các giá trị nhạy cảm đã được che một phần ở tầng service.
	/// </summary>
	public sealed record ManagerProfileDetailResponse
	(
		Guid ManagerId,
		Guid TenantId,
		string RoleCode,
		string FullName,
		string? AvatarUrl,
		string Email,
		string? PhoneNumber,
		DateOnly? DateOfBirth,
		string? CitizenIdMasked,
		string? EmploymentContract,
		string? BankName,
		string? BankAccountNumberMasked,
		bool EmailConfirmed,
		UserStatusEnum UserStatus,
		StaffStatusEnum? StaffStatus,
		DateTimeOffset? FirstPasswordSetAt,
		bool RequiresPasswordChange,
		ManagerInvitationSummary? Invitation,
		DateTimeOffset CreatedAt,
		DateTimeOffset? UpdatedAt);

	public sealed record ManagerInvitationSummary
	(
		Guid InvitationId,
		InvitationStatusEnum Status,
		DateTimeOffset? EmailSentAt,
		DateTimeOffset? AcceptedAt);
}
