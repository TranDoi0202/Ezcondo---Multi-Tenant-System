using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Payrolls
{
	public sealed record PayrollApprovedResponse
	(
		Guid PayrollId,
		Guid TenantId,
		DateOnly PayrollMonth,
		PayrollStatusEnum PayrollStatus,
		int DetailCount,
		decimal TotalNetpay,
		Guid ApprovedByOwnerId,
		DateTimeOffset ApprovedAt,
		int PayrollVersion,
		Guid ManagerRecipientId,
		bool NotificationCreated);
}
