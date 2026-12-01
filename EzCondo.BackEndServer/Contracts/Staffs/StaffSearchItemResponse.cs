using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Staffs
{
	public sealed record StaffSearchItemResponse
	(
		Guid UserId,
		string FullName,
		string? Email,
		string? PhoneNumber,
		UserStatusEnum AccountStatus,
		StaffStatusEnum? StaffStatus,
		DateTimeOffset? FirstPasswordSetAt);
}
