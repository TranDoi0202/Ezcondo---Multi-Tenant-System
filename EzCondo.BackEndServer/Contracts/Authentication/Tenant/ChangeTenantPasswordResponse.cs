namespace EzCondo.BackEndServer.Contracts.Authentication.Tenant;

public sealed record ChangeTenantPasswordResponse(
	DateTimeOffset ChangedAt,
	bool RequiresPasswordChange,
	TenantAccessTokenResponse Session);
