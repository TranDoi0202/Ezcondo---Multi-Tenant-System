using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Staffs
{
	public sealed record UpdateStaffStatusResponse
	(
		Guid StaffId,
		string FullName,
		UserStatusEnum UserStatus,
		StaffStatusEnum? PreviousStaffStatus,
		StaffStatusEnum StaffStatus,
		DateTimeOffset UpdatedAt);
}
