using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Tenants;

public sealed record PlatformTenantListResponse(
	int PageNumber,
	int PageSize,
	int TotalCount,
	int TotalPages,
	IReadOnlyList<PlatformTenantListItemResponse> Items);

public sealed record PlatformTenantListItemResponse(
	Guid Id,
	string LegalName,
	string TaxCode,
	string Address,
	string Code,
	string Slug,
	TenantStatusEnum Status,
	DateTimeOffset? TrialEndsAt,
	DateTimeOffset? SuspensionEffectiveAt,
	DateTimeOffset? SuspendedAt,
	DateTimeOffset CreatedAt,
	DateTimeOffset? UpdatedAt,
	PlatformTenantSubscriptionSummaryResponse? Subscription);

public sealed record PlatformTenantSubscriptionSummaryResponse(
	Guid Id,
	Guid PlanId,
	string PlanName,
	SubscriptionStatusEnum Status,
	int BillingCycleMonthsSnapshot,
	DateOnly StartsAt,
	DateOnly EndsAt);
