using EzCondo.BackEndServer.Contracts.TenantInvoices;

namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public interface ITenantInvoiceDraftService
	{
		Task<CreateTenantInvoiceDraftResult> CreateAsync(
			Guid apartmentId,
			CreateTenantInvoiceDraftRequest request,
			CancellationToken cancellationToken = default);
	}
}
