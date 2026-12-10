using EzCondo.BackEndServer.Contracts.Tenants;

namespace EzCondo.BackEndServer.Services.Tenants;

public interface IPlatformTenantListService
{
	Task<GetPlatformTenantListResult> GetAsync(
		GetPlatformTenantListRequest request,
		CancellationToken cancellationToken = default);
}
