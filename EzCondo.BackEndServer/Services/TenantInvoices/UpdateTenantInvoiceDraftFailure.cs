namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public enum UpdateTenantInvoiceDraftFailure
	{
		None,
		InvalidIdentity,
		StaffRequired,
		TenantNotOperational,
		InvoiceNotFound,
		InvoiceNotDraft,
		InvalidRequest,
		InvalidDeadline,
		InvalidQuantity,
		DetailNotFound,
		ConcurrencyConflict
	}
}
