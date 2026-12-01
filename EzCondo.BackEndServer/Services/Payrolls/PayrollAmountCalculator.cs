using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Services.Staff;

namespace EzCondo.BackEndServer.Services.Payrolls
{
	public static class PayrollAmountCalculator
	{
		public static decimal CalculateWeekendOvertime(
			decimal standardDailySalary,
			decimal overtimeWeekendDays)
		{
			return decimal.Round(
				standardDailySalary *
				overtimeWeekendDays *
				1m,
				2,
				MidpointRounding.AwayFromZero);
		}

		public static decimal CalculateHolidayOvertime(
			decimal standardDailySalary,
			decimal overtimeHolidayDays)
		{
			return decimal.Round(
				standardDailySalary *
				overtimeHolidayDays *
				3m,
				2,
				MidpointRounding.AwayFromZero);
		}

		public static decimal CalculateNetAmount(
			PayrollDetail detail)
		{
			var weekendOvertime =
				CalculateWeekendOvertime(
					detail.StandardDailySalary,
					detail.OvertimeWeekendDays);

			var holidayOvertime =
				CalculateHolidayOvertime(
					detail.StandardDailySalary,
					detail.OvertimeHolidayDays);

			var payableBaseSalary =
				detail.BaseSalary
				+ detail.AdditionalWorkingDayAmount
				- detail.UnpaidLeaveDeduction;

			return decimal.Round(
				payableBaseSalary
				+ detail.Allowance
				+ weekendOvertime
				+ holidayOvertime
				+ detail.BonusAmount
				- detail.Deduction
				- detail.PenaltyAmount,
				2,
				MidpointRounding.AwayFromZero);
		}

		public static decimal CalculateAdditionalWorkingDayAmount(
			decimal standardDailySalary,
			decimal actualWorkingDays)
		{
			var additionalDays = Math.Max(
				0m,
				actualWorkingDays -
				StaffSalaryCalculator.StandardWorkingDays);

			return decimal.Round(
				standardDailySalary * additionalDays,
				2,
				MidpointRounding.AwayFromZero);
		}

		public static decimal CalculateUnpaidLeaveDeduction(
			decimal standardDailySalary,
			decimal actualWorkingDays)
		{
			var missingDays = Math.Max(
				0m,
				StaffSalaryCalculator.StandardWorkingDays - actualWorkingDays);

			return decimal.Round(
				standardDailySalary * missingDays,
				2,
				MidpointRounding.AwayFromZero);
		}
	}
}
