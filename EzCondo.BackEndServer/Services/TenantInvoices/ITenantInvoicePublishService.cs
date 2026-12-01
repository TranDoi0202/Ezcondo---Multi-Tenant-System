using EzCondo.BackEndServer.Contracts.TenantInvoices;

namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public interface ITenantInvoicePublishService
	{
		Task<PublishTenantInvoiceResult> PublishAsync(
			Guid invoiceId,
			PublishTenantInvoiceRequest request,
			CancellationToken cancellationToken = default);
	}
}
