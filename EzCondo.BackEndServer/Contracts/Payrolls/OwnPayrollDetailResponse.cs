namespace EzCondo.BackEndServer.Contracts.Payrolls;

/// <summary>
/// Phiếu lương chi tiết của chính nhân viên đang đăng nhập.
/// Không chứa email hoặc định danh nội bộ của nhân viên khác.
/// </summary>
public sealed record OwnPayrollDetailResponse(
	Guid PayrollId,
	Guid PayrollDetailId,
	string Title,
	DateOnly PayrollMonth,
	DateOnly PeriodFrom,
	DateOnly PeriodTo,
	DateOnly PaymentDate,
	DateTimeOffset PublishedAt,
	string Status,
	decimal BaseSalary,
	decimal StandardDailySalary,
	decimal StandardWorkingDay,
	decimal PaidLeaveDay,
	decimal UnpaidLeaveDay,
	decimal AdditionalWorkingDayAmount,
	decimal UnpaidLeaveDeduction,
	decimal Allowance,
	decimal BonusAmount,
	decimal Deduction,
	decimal PenaltyAmount,
	decimal OvertimeWeekendDays,
	decimal OvertimeHolidayDays,
	decimal WeekendOvertimeAmount,
	decimal HolidayOvertimeAmount,
	decimal TotalEarnings,
	decimal TotalDeductions,
	decimal NetAmount,
	string? ManagerNote,
	string? EmployeeNote);
