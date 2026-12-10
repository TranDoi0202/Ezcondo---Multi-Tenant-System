namespace EzCondo.BackEndServer.Services.SubscriptionInvoices;

public enum GetSubscriptionInvoiceDraftDetailFailure
{
	None,
	InvalidIdentity,
	PlatformAdminRequired,
	InvoiceNotFound,
	InvoiceNotDraft,
	RenewalLinkInvalid,
	InvoiceSnapshotInvalid
}
