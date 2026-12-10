using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Payrolls;

public sealed record PayrollDetailReadResponse
(
	Guid PayrollDetailId,
	Guid StaffId,
	string StaffFullName,
	string StaffEmail,
	PayrollDetailStatusEnum Status,
	decimal BaseSalary,
	decimal StandardDailySalary,
	decimal StandardWorkingDay,
	decimal PaidLeaveDay,
	decimal UnpaidLeaveDay,
	decimal AdditionalWorkingDayAmount,
	decimal UnpaidLeaveDeduction,
	decimal Allowance,
	decimal Deduction,
	decimal BonusAmount,
	decimal PenaltyAmount,
	decimal OvertimeWeekendDays,
	decimal OvertimeHolidayDays,
	decimal NetAmount,
	string? ManagerNote,
	string? EmployeeNote);