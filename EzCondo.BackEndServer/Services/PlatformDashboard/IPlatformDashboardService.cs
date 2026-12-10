using EzCondo.BackEndServer.Contracts.PlatformDashboard;

namespace EzCondo.BackEndServer.Services.PlatformDashboard;

public interface IPlatformDashboardService
{
	Task<GetPlatformDashboardResult> GetAsync(
		CancellationToken cancellationToken = default);

	Task<GetPlatformDashboardResult> RefreshAsync(
		CancellationToken cancellationToken = default);
}
