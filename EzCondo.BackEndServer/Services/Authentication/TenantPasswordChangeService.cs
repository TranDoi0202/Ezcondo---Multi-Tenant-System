using EzCondo.BackEndServer.Contracts.Authentication.Tenant;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Services.Authentication;

public sealed class TenantPasswordChangeService(
	UserManager<User> userManager,
	SignInManager<User> signInManager,
	ICurrentIdentityContext identityContext,
	TimeProvider timeProvider,
	ApplicationDbContext dbContext,
	IRefreshTokenService refreshTokenService,
	IJwtTokenService jwtTokenService,
	IPasswordChangeChallengeService challengeService)
	: ITenantPasswordChangeService
{
	public async Task<ChangeTenantPasswordResponse?> ChangeAsync(
		ChangeTenantPasswordRequest request,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);

		var identity = identityContext.GetRequired();

		if (identity.Scope != RoleScopeEnum.Tenant)
		{
			return null;
		}

		var user = await userManager.FindByIdAsync(
			identity.UserId.ToString());

		if (user is null ||
			user.IsDeleted ||
			user.Status != UserStatusEnum.Active)
		{
			return null;
		}

		if (!string.Equals(
				request.NewPassword,
				request.ConfirmPassword,
				StringComparison.Ordinal))
		{
			return null;
		}

		if (identity.TenantId != user.TenantId)
		{
			return null;
		}

		await using var transaction =
	await dbContext.Database.BeginTransactionAsync(
		cancellationToken);

		try
		{
			var result =
				await userManager.ChangePasswordAsync(
					user,
					request.CurrentPassword,
					request.NewPassword);

			if (!result.Succeeded)
			{
				await transaction.RollbackAsync(
					CancellationToken.None);

				return null;
			}

			var changedAt = timeProvider.GetUtcNow();

			user.FirstPasswordSetAt ??= changedAt;

			var updateResult =
				await userManager.UpdateAsync(user);

			if (!updateResult.Succeeded)
			{
				await transaction.RollbackAsync(
					CancellationToken.None);

				return null;
			}

			await refreshTokenService.RevokeAllAsync(
				identity.UserId,
				"password_changed",
				cancellationToken);

			var session = await IssueTenantSessionAsync(
				user,
				identity.TenantId!.Value,
				cancellationToken);

			await transaction.CommitAsync(
				cancellationToken);

			return new ChangeTenantPasswordResponse(
				changedAt,
				RequiresPasswordChange: false,
				session);
		}
		catch
		{
			await transaction.RollbackAsync(
				CancellationToken.None);

			throw;
		}
	}

	public async Task<TenantAccessTokenResponse?> ChangeFirstLoginAsync(
		string challengeToken,
		FirstLoginChangePasswordRequest request,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);

		if (string.IsNullOrWhiteSpace(challengeToken) ||
			string.IsNullOrWhiteSpace(request.CurrentPassword) ||
			!string.Equals(
				request.NewPassword,
				request.ConfirmPassword,
				StringComparison.Ordinal))
		{
			return null;
		}

		var challenge = await challengeService.FindValidAsync(
			challengeToken,
			cancellationToken);

		if (challenge is null ||
			challenge.User.TenantId != challenge.TenantId ||
			challenge.User.IsDeleted ||
			challenge.User.Status != UserStatusEnum.Active ||
			challenge.User.FirstPasswordSetAt is not null)
		{
			return null;
		}

		var now = timeProvider.GetUtcNow();
		var tenantAvailable = challenge.Tenant.Status == TenantStatusEnum.Active ||
			(challenge.Tenant.Status == TenantStatusEnum.Trial &&
			 challenge.Tenant.TrialEndsAt.HasValue &&
			 challenge.Tenant.TrialEndsAt.Value > now);
		if (!tenantAvailable)
		{
			return null;
		}

		var roleCodes = await dbContext.UserRoles
			.AsNoTracking()
			.Where(x =>
				x.UserId == challenge.UserId &&
				x.Scope == RoleScopeEnum.Tenant &&
				x.TenantId == challenge.TenantId &&
				x.RevokedAt == null &&
				x.Role.Scope == RoleScopeEnum.Tenant &&
				x.Role.TenantId == challenge.TenantId &&
				!x.Role.IsDeleted)
			.Select(x => x.Role.Code)
			.Distinct()
			.OrderBy(x => x)
			.ToListAsync(cancellationToken);

		if (!TenantLoginFlowPolicy.IsResidentOnly(roleCodes))
		{
			return null;
		}

		var passwordResult = await signInManager.CheckPasswordSignInAsync(
			challenge.User,
			request.CurrentPassword,
			lockoutOnFailure: false);

		if (!passwordResult.Succeeded)
		{
			return null;
		}

		await using var transaction = await dbContext.Database
			.BeginTransactionAsync(cancellationToken);

		try
		{
			var changed = await userManager.ChangePasswordAsync(
				challenge.User,
				request.CurrentPassword,
				request.NewPassword);

			if (!changed.Succeeded)
			{
				await transaction.RollbackAsync(CancellationToken.None);
				return null;
			}

			var changedAt = timeProvider.GetUtcNow();
			challenge.User.FirstPasswordSetAt = changedAt;
			var updated = await userManager.UpdateAsync(challenge.User);
			if (!updated.Succeeded ||
				!await challengeService.ConsumeAsync(
					challengeToken,
					changedAt,
					cancellationToken))
			{
				await transaction.RollbackAsync(CancellationToken.None);
				return null;
			}

			await refreshTokenService.RevokeAllAsync(
				challenge.UserId,
				"password_changed",
				cancellationToken);

			var session = await IssueTenantSessionAsync(
				challenge.User,
				challenge.TenantId,
				cancellationToken);

			await transaction.CommitAsync(cancellationToken);
			return session;
		}
		catch
		{
			await transaction.RollbackAsync(CancellationToken.None);
			throw;
		}
	}

	private async Task<TenantAccessTokenResponse> IssueTenantSessionAsync(
		User user,
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		var tenant = await dbContext.Tenants
			.AsNoTracking()
			.SingleAsync(x => x.Id == tenantId, cancellationToken);

		var roleCodes = await dbContext.UserRoles
			.AsNoTracking()
			.Where(x =>
				x.UserId == user.Id &&
				x.Scope == RoleScopeEnum.Tenant &&
				x.TenantId == tenantId &&
				x.RevokedAt == null &&
				x.Role.Scope == RoleScopeEnum.Tenant &&
				x.Role.TenantId == tenantId &&
				!x.Role.IsDeleted)
			.Select(x => x.Role.Code)
			.Distinct()
			.OrderBy(x => x)
			.ToListAsync(cancellationToken);

		if (roleCodes.Count == 0)
		{
			throw new InvalidOperationException(
				"Tài khoản không còn role Tenant hoạt động.");
		}

		var refreshToken = await refreshTokenService.IssueAsync(
			user.Id,
			RoleScopeEnum.Tenant,
			tenantId,
			cancellationToken);

		var accessToken = jwtTokenService.CreateAccessToken(
			user,
			RoleScopeEnum.Tenant,
			roleCodes,
			refreshToken.SessionId);

		return new TenantAccessTokenResponse(
			accessToken.Token,
			"Bearer",
			accessToken.ExpiresAt,
			user.Id,
			user.Email!,
			user.FullName,
			tenant.Id,
			tenant.Slug,
			roleCodes,
			RequiresPasswordChange: false,
			refreshToken.RawToken,
			refreshToken.ExpiresAt);
	}
}
