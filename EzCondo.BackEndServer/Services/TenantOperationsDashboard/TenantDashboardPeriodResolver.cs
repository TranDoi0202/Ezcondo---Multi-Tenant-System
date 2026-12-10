namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard;

public sealed class TenantDashboardPeriodResolver(
	TimeProvider timeProvider)
{
	public TenantDashboardPeriod GetCurrent()
	{
		var timeZoneId = OperatingSystem.IsWindows()
			? "SE Asia Standard Time"
			: "Asia/Ho_Chi_Minh";

		var localNow =
			TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
				timeProvider.GetUtcNow(),
				timeZoneId);

		var date = DateOnly.FromDateTime(localNow.DateTime);

		var quarter = ((date.Month - 1) / 3) + 1;

		var fromMonth = ((quarter - 1) * 3) + 1;

		var from = new DateOnly(
			date.Year,
			fromMonth,
			1);

		var to = from
			.AddMonths(3)
			.AddDays(-1);

		return new TenantDashboardPeriod(
			date.Year,
			quarter,
			from,
			to);
	}
}