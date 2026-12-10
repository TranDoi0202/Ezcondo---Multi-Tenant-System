using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Services.Authentication;

public interface IRefreshTokenService
{
	Task<IssuedRefreshToken> IssueAsync(
		Guid userId,
		RoleScopeEnum scope,
		Guid? tenantId,
		CancellationToken cancellationToken = default);

	Task<RefreshTokenRotationResult?> RotateAsync(
		string rawToken,
		RoleScopeEnum expectedScope,
		Guid? expectedTenantId,
		CancellationToken cancellationToken = default);

	Task RevokeAllAsync(
		Guid userId,
		string reason,
		CancellationToken cancellationToken = default);

	Task<int> RevokeSessionAsync(
		Guid userId,
		Guid sessionId,
		string reason,
		CancellationToken cancellationToken = default);
}

public sealed record IssuedRefreshToken(
	Guid Id,
	Guid SessionId,
	string RawToken,
	DateTimeOffset ExpiresAt);

public sealed record RefreshTokenRotationResult(
	Guid UserId,
	RoleScopeEnum Scope,
	Guid? TenantId,
	IssuedRefreshToken Replacement);
