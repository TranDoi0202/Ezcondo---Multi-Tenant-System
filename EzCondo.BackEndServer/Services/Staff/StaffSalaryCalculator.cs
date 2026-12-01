namespace EzCondo.BackEndServer.Services.Staff
{
	public static class StaffSalaryCalculator
	{
		public const int StandardWorkingDays = 26;

		public static decimal CalculateStandardDailySalary(
			decimal monthlyBaseSalary)
		{
			if (monthlyBaseSalary <= 0)
				throw new ArgumentOutOfRangeException(
					nameof(monthlyBaseSalary));

			return decimal.Round(
				monthlyBaseSalary / StandardWorkingDays,
				2,
				MidpointRounding.AwayFromZero);
		}
	}
}
