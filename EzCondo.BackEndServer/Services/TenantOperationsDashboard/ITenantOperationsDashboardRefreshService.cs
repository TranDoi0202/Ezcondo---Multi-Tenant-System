namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard;

public interface ITenantOperationsDashboardRefreshService
{
	Task RefreshTenantAsync(
		Guid tenantId,
		CancellationToken cancellationToken = default);

	Task RefreshAllAsync(
		CancellationToken cancellationToken = default);
}