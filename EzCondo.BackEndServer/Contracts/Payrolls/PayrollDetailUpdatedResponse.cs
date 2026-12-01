using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Payrolls
{
	public sealed record PayrollDetailUpdatedResponse
	(
		Guid PayrollId,
		Guid PayrollDetailId,
		Guid StaffId,
		string StaffFullName,
		string StaffEmail,
		DateOnly PayrollMonth,
		PayrollStatusEnum PayrollStatus,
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
		string? EmployeeNote,
		int PayrollVersion,
		bool ReconfirmationRequired);
}
