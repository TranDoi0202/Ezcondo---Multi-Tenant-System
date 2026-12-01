namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public enum PublishTenantInvoiceFailure
	{
		None,
		InvalidIdentity,
		StaffRequired,
		TenantOperational,
		InvoiceNotFound,
		InvoiceNotDraft,
		InvalidInvoice,
		InvalidPaymentDeadline,
		ConcurrencyConflict,
		InvalidRequest
	}
}
