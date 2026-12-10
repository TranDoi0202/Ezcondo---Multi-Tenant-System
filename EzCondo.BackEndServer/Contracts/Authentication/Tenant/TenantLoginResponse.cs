public sealed record TenantAccessTokenResponse
(
	string AccessToken,
	string TokenType,
	DateTimeOffset ExpiresAt,
	Guid UserId,
	string Email,
	string FullName,
	Guid TenantId,
	string TenantSlug,
	IReadOnlyCollection<string> RoleCodes,
	bool RequiresPasswordChange,
	string? RefreshToken = null,
	DateTimeOffset? RefreshTokenExpiresAt = null
);

public sealed record TenantLoginOptionResponse
(
	Guid TenantId,
	string TenantName,
	string TenantSlug
);

public sealed record PasswordChangeChallengeResponse
(
	string ChallengeToken,
	DateTimeOffset ExpiresAt,
	Guid UserId,
	string Email,
	string FullName,
	Guid TenantId,
	string TenantName,
	string TenantSlug
);

public enum TenantLoginNextStep
{
	AccessTokenIssued = 0,
	SelectTenant = 1,
	ChangePassword = 2
}

public sealed record TenantLoginDiscoveryResponse
(
	TenantLoginNextStep NextStep,
	TenantAccessTokenResponse? AccessToken,
	IReadOnlyCollection<TenantLoginOptionResponse> Tenants,
	PasswordChangeChallengeResponse? PasswordChangeChallenge = null
);
