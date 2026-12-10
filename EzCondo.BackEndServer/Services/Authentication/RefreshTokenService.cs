using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.WebUtilities;
using System.Security.Cryptography;
using System.Text;

namespace EzCondo.BackEndServer.Services.Authentication;

public sealed class RefreshTokenService(
	ApplicationDbContext dbContext,
	IOptions<JwtOptions> jwtOptions,
	TimeProvider timeProvider)
	: IRefreshTokenService
{
	private readonly JwtOptions options = jwtOptions.Value;

	public async Task<IssuedRefreshToken> IssueAsync(
		Guid userId,
		RoleScopeEnum scope,
		Guid? tenantId,
		CancellationToken cancellationToken = default)
	{
		ValidateScope(scope, tenantId);

		var now = timeProvider.GetUtcNow();
		var rawToken = CreateRawToken();
		var issued = new IssuedRefreshToken(
			Guid.NewGuid(),
			Guid.NewGuid(),
			rawToken,
			now.AddDays(options.RefreshTokenDays));

		dbContext.RefreshTokens.Add(new RefreshToken
		{
			Id = issued.Id,
			SessionId = issued.SessionId,
			UserId = userId,
			Scope = scope,
			TenantId = tenantId,
			TokenHash = Hash(rawToken),
			CreatedAt = now,
			ExpiresAt = issued.ExpiresAt
		});

		await dbContext.SaveChangesAsync(cancellationToken);
		return issued;
	}

	public async Task<RefreshTokenRotationResult?> RotateAsync(
		string rawToken,
		RoleScopeEnum expectedScope,
		Guid? expectedTenantId,
		CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(rawToken))
		{
			return null;
		}

		if (expectedScope == RoleScopeEnum.Platform && expectedTenantId is not null)
		{
			throw new ArgumentException(
				"Platform refresh token không được có TenantId.");
		}

		var now = timeProvider.GetUtcNow();
		var hash = Hash(rawToken.Trim());
		var current = await dbContext.RefreshTokens
			.AsNoTracking()
			.SingleOrDefaultAsync(x =>
				x.TokenHash == hash &&
				x.Scope == expectedScope &&
				(expectedScope == RoleScopeEnum.Platform
					? x.TenantId == null
					: expectedTenantId == null || x.TenantId == expectedTenantId) &&
				x.RevokedAt == null &&
				x.ExpiresAt > now,
			cancellationToken);

		if (current is null)
		{
			return null;
		}

		var replacementRawToken = CreateRawToken();
		var replacement = new IssuedRefreshToken(
			Guid.NewGuid(),
			current.SessionId,
			replacementRawToken,
			now.AddDays(options.RefreshTokenDays));

		await using var transaction = await dbContext.Database
			.BeginTransactionAsync(cancellationToken);

		// The replacement token must be inserted before the current token points
		// to it. PostgreSQL enforces the self-referencing foreign key
		// (replaced_by_token_id -> refresh_tokens.id) immediately, so updating
		// the current row first would fail with SQLSTATE 23503.
		dbContext.RefreshTokens.Add(new RefreshToken
		{
			Id = replacement.Id,
			SessionId = replacement.SessionId,
			UserId = current.UserId,
			Scope = current.Scope,
			TenantId = current.TenantId,
			TokenHash = Hash(replacementRawToken),
			CreatedAt = now,
			ExpiresAt = replacement.ExpiresAt
		});

		await dbContext.SaveChangesAsync(cancellationToken);

		var affected = await dbContext.RefreshTokens
			.Where(x =>
				x.Id == current.Id &&
				x.RevokedAt == null &&
				x.ExpiresAt > now)
			.ExecuteUpdateAsync(setters => setters
				.SetProperty(x => x.RevokedAt, now)
				.SetProperty(x => x.LastUsedAt, now)
				.SetProperty(x => x.ReplacedByTokenId, replacement.Id)
				.SetProperty(x => x.RevocationReason, "rotated"),
				cancellationToken);

		if (affected != 1)
		{
			await transaction.RollbackAsync(CancellationToken.None);
			return null;
		}
		await transaction.CommitAsync(cancellationToken);

		return new(
			current.UserId,
			current.Scope,
			current.TenantId,
			replacement);
	}

	public Task RevokeAllAsync(
		Guid userId,
		string reason,
		CancellationToken cancellationToken = default)
	{
		var now = timeProvider.GetUtcNow();
		return dbContext.RefreshTokens
			.Where(x => x.UserId == userId && x.RevokedAt == null)
			.ExecuteUpdateAsync(setters => setters
				.SetProperty(x => x.RevokedAt, now)
				.SetProperty(x => x.LastUsedAt, now)
				.SetProperty(x => x.RevocationReason, reason),
				cancellationToken);
	}

	public Task<int> RevokeSessionAsync(
		Guid userId,
		Guid sessionId,
		string reason,
		CancellationToken cancellationToken = default)
	{
		var now = timeProvider.GetUtcNow();
		return dbContext.RefreshTokens
			.Where(x =>
				x.UserId == userId &&
				x.SessionId == sessionId &&
				x.RevokedAt == null)
			.ExecuteUpdateAsync(setters => setters
				.SetProperty(x => x.RevokedAt, now)
				.SetProperty(x => x.LastUsedAt, now)
				.SetProperty(x => x.RevocationReason, reason),
				cancellationToken);
	}

	private static string CreateRawToken()
	{
		return WebEncoders.Base64UrlEncode(
			RandomNumberGenerator.GetBytes(64));
	}

	private static string Hash(string rawToken)
	{
		return Convert.ToHexString(
			SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)))
			.ToLowerInvariant();
	}

	private static void ValidateScope(
		RoleScopeEnum scope,
		Guid? tenantId)
	{
		if (scope == RoleScopeEnum.Platform && tenantId is not null ||
			scope == RoleScopeEnum.Tenant && tenantId is null)
		{
			throw new ArgumentException(
				"TenantId không khớp với scope của refresh token.");
		}
	}
}
