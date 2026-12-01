using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.TenantInvoices
{
	public sealed record TenantInvoiceDraftResponse
	(
		Guid Id,
		Guid TenantId,
		Guid ApartmentId,
		string ApartmentNo,
		string InvoiceNo,
		DateOnly BillingPeriod,
		DateTimeOffset PaymentDeadlineAt,
		TenantInvoiceStatus Status,
		decimal TotalAmount,
		string Currency,
		Guid CreatedByStaff,
		DateTimeOffset CreatedAt,
		DateTimeOffset? UpdatedAt,
		IReadOnlyList<TenantInvoiceDraftLineResponse> Details);

	public sealed record TenantInvoiceDraftLineResponse(
		Guid Id,
		Guid ServiceId,
		string ServiceCode,
		string ServiceName,
		decimal Quantity,
		decimal UnitPrice,
		decimal Amount,
		string? Description
	);
}
