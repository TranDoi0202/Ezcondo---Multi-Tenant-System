using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;

namespace EzCondo.BackEndServer.Services.Authentication;

public interface IPasswordChangeChallengeService
{
	Task<IssuedPasswordChangeChallenge> IssueAsync(
		PasswordChangeChallenge challenge,
		CancellationToken cancellationToken = default);

	Task<PasswordChangeChallenge?> FindValidAsync(
		string rawToken,
		CancellationToken cancellationToken = default);

	Task<bool> ConsumeAsync(
		string rawToken,
		DateTimeOffset consumedAt,
		CancellationToken cancellationToken = default);
}

public sealed record IssuedPasswordChangeChallenge(
	Guid Id,
	string RawToken,
	DateTimeOffset ExpiresAt);
