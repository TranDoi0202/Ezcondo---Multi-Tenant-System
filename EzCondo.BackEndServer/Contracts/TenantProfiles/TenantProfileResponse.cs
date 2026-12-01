using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.TenantProfiles
{
	public sealed record TenantProfileResponse
	(
		Guid UserId,
		string FullName,
		string Email,
		string? PhoneNumber,
		string? AvatarUrl,
		DateOnly? DateOfBirth,
		string? CitizenIdMasked,
		IReadOnlyCollection<string> RoleCodes,
		UserStatusEnum UserStatus,
		StaffStatusEnum? StaffStatus,
		string? BankName,
		string? BankAccountNumberMasked,
		string TenantName,
		string TenantAddress,
		TenantStatusEnum TenantStatus,
		string? ApartmentNumber,
		DateTimeOffset CreatedAt,
		DateTimeOffset? UpdatedAt);
}
