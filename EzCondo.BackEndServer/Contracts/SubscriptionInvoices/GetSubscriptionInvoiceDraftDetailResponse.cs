using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.SubscriptionInvoices;

public sealed record GetSubscriptionInvoiceDraftDetailResponse(
	Guid InvoiceId,
	string InvoiceNo,
	SubscriptionInvoiceStatus Status,
	SubscriptionInvoiceDraftTenantResponse Tenant,
	SubscriptionInvoiceDraftSubscriptionResponse Subscription,
	SubscriptionInvoiceDraftRenewalResponse RenewalRequest,
	SubscriptionInvoiceDraftPlanResponse Plan,
	DateOnly BillingPeriodFrom,
	DateOnly BillingPeriodTo,
	DateTimeOffset DueAt,
	decimal TotalAmount,
	decimal PaidAmount,
	string Currency,
	SubscriptionInvoiceDraftAuditResponse Audit,
	SubscriptionInvoiceDraftActionsResponse Actions);

public sealed record SubscriptionInvoiceDraftTenantResponse(
	Guid Id,
	string Code,
	string Slug,
	string LegalName);

public sealed record SubscriptionInvoiceDraftSubscriptionResponse(
	Guid Id,
	SubscriptionStatusEnum CurrentStatus,
	DateOnly CurrentEndsAt);

public sealed record SubscriptionInvoiceDraftRenewalResponse(
	Guid Id,
	SubscriptionRenewalRequestStatus Status,
	DateOnly CurrentEndsAtSnapshot,
	DateTimeOffset? TenantRespondedAt,
	DateTimeOffset? PlatformReviewedAt);

public sealed record SubscriptionInvoiceDraftPlanResponse(
	Guid Id,
	string Name,
	int BillingCycleMonths,
	decimal Price,
	string Currency);

public sealed record SubscriptionInvoiceDraftAuditResponse(
	Guid CreatedByAdminId,
	DateTimeOffset CreatedAt,
	Guid? IssuedByAdminId,
	DateTimeOffset? IssuedAt);

public sealed record SubscriptionInvoiceDraftActionsResponse(
	bool CanIssue,
	bool CanEdit,
	bool CanDelete,
	bool CanPay);
