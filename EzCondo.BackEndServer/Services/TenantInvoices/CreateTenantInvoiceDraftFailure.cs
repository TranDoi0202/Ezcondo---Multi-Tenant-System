namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public enum CreateTenantInvoiceDraftFailure
	{
		None,
		InvalidIdentity,
		StaffRequired,
		ApartmentNotFound,
		TenantClosed,
		InvalidBillingPeriod,
		PaymentDeadlineInvalid,
		InvoiceAlreadyExists,
		RequiredServiceMissing,
		ServicePriceInvalid,
		UtilityReadingMissing,
		UtilityReadingInvalid,
		VehicleRegistrationInvalid,
		TenantNotOperational
	}
}
