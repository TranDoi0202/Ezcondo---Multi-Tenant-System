using System.Security.Cryptography;
using System.Text;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Services.Authentication;

public sealed class PasswordChangeChallengeService(
	ApplicationDbContext dbContext,
	TimeProvider timeProvider)
	: IPasswordChangeChallengeService
{
	private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

	public async Task<IssuedPasswordChangeChallenge> IssueAsync(
		PasswordChangeChallenge challenge,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(challenge);

		var now = timeProvider.GetUtcNow();
		var id = challenge.Id == Guid.Empty ? Guid.NewGuid() : challenge.Id;
		var rawToken = $"{id:N}.{WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32))}";
		var expiresAt = now.Add(Lifetime);

		challenge.Id = id;
		challenge.CreatedAt = now;
		challenge.ExpiresAt = expiresAt;
		challenge.UsedAt = null;
		challenge.TokenHash = Hash(rawToken);

		dbContext.PasswordChangeChallenges.Add(challenge);
		await dbContext.SaveChangesAsync(cancellationToken);

		return new IssuedPasswordChangeChallenge(id, rawToken, expiresAt);
	}

	public async Task<PasswordChangeChallenge?> FindValidAsync(
		string rawToken,
		CancellationToken cancellationToken = default)
	{
		if (!TryParseId(rawToken, out var id))
		{
			return null;
		}

		var now = timeProvider.GetUtcNow();
		var hash = Hash(rawToken.Trim());

		return await dbContext.PasswordChangeChallenges
			.Include(x => x.User)
			.Include(x => x.Tenant)
			.SingleOrDefaultAsync(
				x => x.Id == id &&
					x.TokenHash == hash &&
					x.UsedAt == null &&
					x.ExpiresAt > now,
				cancellationToken);
	}

	public async Task<bool> ConsumeAsync(
		string rawToken,
		DateTimeOffset consumedAt,
		CancellationToken cancellationToken = default)
	{
		if (!TryParseId(rawToken, out var id))
		{
			return false;
		}

		var now = timeProvider.GetUtcNow();
		var hash = Hash(rawToken.Trim());
		var affected = await dbContext.PasswordChangeChallenges
			.Where(x =>
				x.Id == id &&
				x.TokenHash == hash &&
				x.UsedAt == null &&
				x.ExpiresAt > now)
			.ExecuteUpdateAsync(setters => setters
				.SetProperty(x => x.UsedAt, consumedAt), cancellationToken);

		return affected == 1;
	}

	private static bool TryParseId(string? rawToken, out Guid id)
	{
		id = Guid.Empty;
		if (string.IsNullOrWhiteSpace(rawToken))
		{
			return false;
		}

		rawToken = rawToken.Trim();
		var separator = rawToken.IndexOf('.');
		return separator > 0 &&
			Guid.TryParseExact(rawToken[..separator], "N", out id) &&
			rawToken.Length > separator + 1;
	}

	private static string Hash(string rawToken) =>
		Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)))
			.ToLowerInvariant();
}
