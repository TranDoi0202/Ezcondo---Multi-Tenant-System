using EzCondo.BackEndServer.Contracts.TenantServices;

namespace EzCondo.BackEndServer.Services.TenantServices
{
	public interface ITenantServiceManagementService
	{
		Task<CreateTenantServiceResult> CreateAsync(
			CreateTenantServiceRequest request,
			CancellationToken cancellationToken = default);

		Task<UpdateTenantServiceResult> UpdateAsync(
			Guid serviceId,
			UpdateTenantServiceRequest request,
			CancellationToken cancellationToken = default);

		Task<GetTenantServiceListResult> GetListAsync(
			GetTenantServiceListRequest request,
			CancellationToken cancellationToken = default);
	}
}
