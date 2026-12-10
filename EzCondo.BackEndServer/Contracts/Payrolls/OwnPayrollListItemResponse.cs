namespace EzCondo.BackEndServer.Contracts.Payrolls;

public sealed record OwnPayrollListItemResponse(
	Guid PayrollId,
	Guid PayrollDetailId,
	string Title,
	DateOnly PayrollMonth,
	DateOnly PeriodFrom,
	DateOnly PeriodTo,
	DateOnly PaymentDate,
	decimal BaseSalary,
	decimal Allowance,
	decimal BonusAmount,
	decimal Deduction,
	decimal PenaltyAmount,
	decimal OvertimeWeekendDays,
	decimal OvertimeHolidayDays,
	decimal NetAmount,
	DateTimeOffset PublishedAt);
