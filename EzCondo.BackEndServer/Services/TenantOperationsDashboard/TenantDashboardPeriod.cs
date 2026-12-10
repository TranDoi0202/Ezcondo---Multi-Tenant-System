namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard;

public sealed record TenantDashboardPeriod(
	int Year,
	int Quarter,
	DateOnly From,
	DateOnly To);