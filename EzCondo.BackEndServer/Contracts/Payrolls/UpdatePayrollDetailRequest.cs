namespace EzCondo.BackEndServer.Contracts.Payrolls
{
	public sealed record UpdatePayrollDetailRequest
	(
		decimal StandardWorkingDay,
		decimal Allowance,
		decimal Deduction,
		decimal BonusAmount,
		decimal PenaltyAmount,
		decimal OvertimeWeekendDays,
		decimal OvertimeHolidayDays,
		string? ManagerNote,
		int ExpectedPayrollVersion);
}
