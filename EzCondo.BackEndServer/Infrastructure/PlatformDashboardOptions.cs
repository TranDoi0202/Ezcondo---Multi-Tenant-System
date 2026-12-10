namespace EzCondo.BackEndServer.Infrastructure.PlatformDashboard;

public sealed class PlatformDashboardOptions
{
	public const string SectionName = "PlatformDashboard";

	public bool Enabled { get; set; } = true;

	public int RefreshIntervalMinutes { get; set; } = 15;

	public int StaleAfterMinutes { get; set; } = 30;
}
