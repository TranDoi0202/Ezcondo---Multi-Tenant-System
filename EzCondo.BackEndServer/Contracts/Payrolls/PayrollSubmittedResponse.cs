using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Payrolls
{
	public sealed record PayrollSubmittedResponse
	(
		Guid PayrollId,
		DateOnly PayrollMonth,
		PayrollStatusEnum Status,
		int DetailCount,
		decimal TotalNetpay,
		int PayrollVersion,
		int OwnerNotificationCount,
		DateTimeOffset SubmittedAt);
}
