namespace EzCondo.BackEndServer.Services.SubscriptionInvoices;

public enum GetSubscriptionPaymentStatusFailure
{
	None,
	InvalidIdentity,
	TenantAdminRequired,
	InvoiceNotFound
}
