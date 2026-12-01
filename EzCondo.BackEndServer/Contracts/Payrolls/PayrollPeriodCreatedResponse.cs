using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Payrolls
{
	public sealed record PayrollPeriodCreatedResponse
	(
		Guid PayrollId,
		DateOnly PayrollMonth,
		DateOnly PeriodFrom,
		DateOnly PeriodTo,
		DateOnly PaymentDate,
		PayrollStatusEnum Status,
		int EmployeeCount,
		decimal TotalBaseSalary,
		decimal TotalAllowance,
		decimal TotalBonus,
		decimal TotalDeduction,
		decimal TotalPenalty,
		decimal TotalNetAmount,
		IReadOnlyCollection<string> Warnings);
}
