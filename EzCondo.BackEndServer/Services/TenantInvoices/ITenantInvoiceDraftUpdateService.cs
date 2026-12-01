using EzCondo.BackEndServer.Contracts.TenantInvoices;

namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public interface ITenantInvoiceDraftUpdateService
	{
		Task<UpdateTenantInvoiceDraftResult> UpdateAsync(
			Guid invoiceId,
			UpdateTenantInvoiceDraftRequest request,
			CancellationToken cancellationToken = default);
	}
}
