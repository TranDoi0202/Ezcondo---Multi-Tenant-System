using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.TenantInformation;

public sealed record TenantInformationResponse(
	Guid TenantId,
	string Code,
	string Slug,
	string LegalName,
	string TaxCode,
	string Address,
	TenantStatusEnum Status,
	DateTimeOffset? TrialEndsAt,
	DateTimeOffset CreatedAt,
	DateTimeOffset? UpdatedAt,
	TenantSubscriptionSummaryResponse? Subscription);