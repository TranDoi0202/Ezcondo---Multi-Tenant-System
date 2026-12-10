namespace EzCondo.BackEndServer.Infrastructure;

public sealed class TenantOperationsDashboardOptions
{
	public const string SectionName =
		"TenantOperationsDashboard";

	public bool Enabled { get; set; } = true;

	public int RefreshIntervalMinutes { get; set; } = 15;

	public int StaleAfterMinutes { get; set; } = 30;
}