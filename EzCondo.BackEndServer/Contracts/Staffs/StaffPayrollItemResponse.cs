using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Staffs
{
	public sealed record StaffPayrollItemResponse
	(
		Guid PayrollId,
		string Title,
		int Version,
		PayrollStatusEnum Status,
		decimal BaseSalary,
		decimal Allowance,
		decimal Deduction,
		decimal NetAmount,
		DateTimeOffset CreatedAt,
		DateTimeOffset? PublishedAt);
}
