namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard;

public interface ITenantOperationsDashboardCalculator
{
	Task<TenantOperationsDashboardSnapshotPayload> CalculateAsync(
		Guid tenantId,
		TenantDashboardPeriod period,
		DateTimeOffset dataThrough,
		CancellationToken cancellationToken = default);
}