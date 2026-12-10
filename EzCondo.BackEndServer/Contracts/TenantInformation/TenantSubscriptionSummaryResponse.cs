using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.TenantInformation;

public sealed record TenantSubscriptionSummaryResponse(
	Guid SubscriptionId,
	Guid PlanId,
	string PlanName,
	SubscriptionStatusEnum Status,
	int BillingCycleMonths,
	DateOnly StartsAt,
	DateOnly EndsAt);