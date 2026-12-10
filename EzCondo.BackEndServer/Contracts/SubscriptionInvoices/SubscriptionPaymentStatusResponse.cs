namespace EzCondo.BackEndServer.Contracts.SubscriptionInvoices;

public sealed record SubscriptionPaymentStatusResponse(
	Guid InvoiceId,
	string InvoiceNo,
	string InvoiceStatus,
	string? PaymentRequestStatus,
	string? PaymentAttemptStatus,
	string? RenewalStatus,
	decimal TotalAmount,
	decimal PaidAmount,
	decimal RemainingAmount,
	string Currency,
	bool IsPaid,
	bool QrVisible,
	DateTimeOffset? PaidAt,
	DateTimeOffset? PaymentLinkExpiresAt);
