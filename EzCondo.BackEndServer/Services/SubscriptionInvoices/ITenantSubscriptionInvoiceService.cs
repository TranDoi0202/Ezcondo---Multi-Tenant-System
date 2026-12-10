namespace EzCondo.BackEndServer.Services.SubscriptionInvoices
{
	public interface ITenantSubscriptionInvoiceService
	{
		Task<GetActionRequiredSubscriptionInvoiceResult> GetActionRequiredAsync(
			CancellationToken cancellationToken = default);

		Task<GetSubscriptionPaymentStatusResult> GetPaymentStatusAsync(
			Guid invoiceId,
			CancellationToken cancellationToken = default);
	}
}
