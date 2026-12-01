using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EzCondo.Mobile.Contracts.TenantProfiles
{
	public sealed record TenantProfileDto
	(
		Guid UserId,
		string FullName,
		string Email,
		string? PhoneNumber,
		string? AvatarUrl,
		DateOnly? DateOfBirth,
		string? CitizenIdMasked,
		IReadOnlyList<string> RoleCodes,
		int UserStatus,
		int? StaffStatus,
		string? BankName,
		string? BankAccountNumberMasked,
		string TenantName,
		string TenantAddress,
		int TenantStatus,
		string? ApartmentNumber,
		DateTimeOffset CreatedAt,
		DateTimeOffset? UpdatedAt);
}
