using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Staffs
{
	public sealed record StaffDetailResponse
	(
		Guid StaffId,
		string FullName,
		string? AvatarUrl,
		string? Email,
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
		DateTimeOffset CreatedAt,
		DateTimeOffset? UpdatedAt,
		StaffPayrollPageResponse Payrolls);
}
