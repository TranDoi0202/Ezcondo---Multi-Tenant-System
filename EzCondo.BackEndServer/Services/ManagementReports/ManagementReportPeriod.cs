namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public static class ManagementReportPeriod
	{
		public static (
			DateOnly From,
			DateOnly To) ForQuarter(
			int year,
			int quarter)
		{
			if(year < 2000 || year > 2100)
			{
				throw new ArgumentOutOfRangeException(nameof(year));
			}

			if(quarter is < 1 or > 4)
			{
				throw new ArgumentOutOfRangeException(nameof(quarter));
			}

			var startMonth = ((quarter - 1) * 3) + 1;

			var from = new DateOnly(year, startMonth, 1);

			var to = from.AddMonths(3).AddDays(-1);

			return (from, to);
		}
	}
}
