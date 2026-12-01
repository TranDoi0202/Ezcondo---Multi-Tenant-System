using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.TenantInvoices
{
	public sealed record TenantInvoicePublishedResponse
	(
		Guid Id,
		Guid TenantId,
		Guid ApartmentId,
		string ApartmentNo,
		string InvoiceNo,
		TenantInvoiceStatus Status,
		DateTimeOffset BillingPeriod,
		DateTimeOffset PaymentDeadlineAt,
		decimal TotalAmount,
		string Currency,
		Guid PublishedByStaff,
		DateTimeOffset PublishedAt,
		DateTimeOffset? UpdatedAt
	);
}
