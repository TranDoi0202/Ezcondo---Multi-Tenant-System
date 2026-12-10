using EzCondo.BackEndServer.Contracts.Authentication.Platform;
using EzCondo.BackEndServer.Contracts.Authentication.Tenant;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using EzCondo.BackEndServer.Contracts.Authentication;

namespace EzCondo.BackEndServer.Services.Authentication
{
	public sealed class AuthService(
		UserManager<User> userManager,
		SignInManager<User> signInManager,
		ApplicationDbContext dbcontext,
		IJwtTokenService jwtTokenService,
		IRefreshTokenService refreshTokenService,
		TimeProvider timeProvider,
		IPasswordChangeChallengeService passwordChangeChallengeService)
		: IAuthService
	{
		public async Task<PlatformLoginResult> LoginPlatformAsync(
			PlatformLoginRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if (string.IsNullOrWhiteSpace(request.Email) ||
				string.IsNullOrWhiteSpace(request.Password))
			{
				return PlatformLoginResult.Failed(
					LoginFailure.InvalidCredentials);
			}

			var email = request.Email.Trim();

			var normalizedEmail =
				userManager.NormalizeEmail(email);

			var user = await dbcontext.Users
				.SingleOrDefaultAsync(
					x =>
						x.TenantId == null &&
						x.NormalizedEmail == normalizedEmail &&
						!x.IsDeleted,
					cancellationToken);

			if (user is null)
			{
				return PlatformLoginResult.Failed(LoginFailure.InvalidCredentials);
			}

			if(user.TenantId is not null || !CanSignIn(user)){
				return PlatformLoginResult.Failed(LoginFailure.AccountUnavailable);
			}

			var passwordResult =
				await signInManager.CheckPasswordSignInAsync(
					user,
					request.Password,
					lockoutOnFailure: true);

			if (passwordResult.IsLockedOut)
			{
				return PlatformLoginResult.Failed(LoginFailure.LockedOut);
			}

			if (!passwordResult.Succeeded)
			{
				return PlatformLoginResult.Failed(LoginFailure.InvalidCredentials);
			}

			var roleCodes = await dbcontext.UserRoles
				.AsNoTracking()
				.Where(x =>
					x.UserId == user.Id &&
					x.Scope == RoleScopeEnum.Platform &&
					x.TenantId == null &&
					x.RevokedAt == null &&
					x.Role.Scope == RoleScopeEnum.Platform &&
					x.Role.TenantId == null &&
					x.Role.Code == DbInitializer.PlatformAdminRoleCode &&
					!x.Role.IsDeleted)
				.Select(x => x.Role.Code)
				.Distinct()
				.OrderBy(x => x)
				.ToListAsync(cancellationToken);

			if(roleCodes.Count != 1)
			{
				return PlatformLoginResult.Failed(LoginFailure.NoActiveRole);
			}

			var refreshToken = await refreshTokenService.IssueAsync(
				user.Id,
				RoleScopeEnum.Platform,
				null,
				cancellationToken);

			var accessToken = jwtTokenService.CreateAccessToken(
				user,
				RoleScopeEnum.Platform,
				roleCodes,
				refreshToken.SessionId);

			return PlatformLoginResult.Success(
				new PlatformLoginResponse(
					accessToken.Token,
					"Bearer",
					accessToken.ExpiresAt,
					user.Id,
					user.Email!,
					user.FullName,
					roleCodes,
					refreshToken.RawToken,
					refreshToken.ExpiresAt));
		}

		public async Task<PlatformLoginResult> RefreshPlatformAsync(
			RefreshTokenRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			var rotation = await refreshTokenService.RotateAsync(
				request.RefreshToken,
				RoleScopeEnum.Platform,
				null,
				cancellationToken);

			if (rotation is null)
			{
				return PlatformLoginResult.Failed(
					LoginFailure.InvalidRefreshToken);
			}

			var user = await dbcontext.Users
				.SingleOrDefaultAsync(x =>
					x.Id == rotation.UserId &&
					x.TenantId == null &&
					!x.IsDeleted,
					cancellationToken);

			if (user is null || !CanSignIn(user))
			{
				return PlatformLoginResult.Failed(
					LoginFailure.AccountUnavailable);
			}

			var roleCodes = await dbcontext.UserRoles
				.AsNoTracking()
				.Where(x =>
					x.UserId == user.Id &&
					x.Scope == RoleScopeEnum.Platform &&
					x.TenantId == null &&
					x.RevokedAt == null &&
					x.Role.Scope == RoleScopeEnum.Platform &&
					x.Role.TenantId == null &&
					x.Role.Code == DbInitializer.PlatformAdminRoleCode &&
					!x.Role.IsDeleted)
				.Select(x => x.Role.Code)
				.Distinct()
				.OrderBy(x => x)
				.ToListAsync(cancellationToken);

			if (roleCodes.Count != 1)
			{
				return PlatformLoginResult.Failed(
					LoginFailure.NoActiveRole);
			}

			var accessToken = jwtTokenService.CreateAccessToken(
				user,
				RoleScopeEnum.Platform,
				roleCodes,
				rotation.Replacement.SessionId);

			return PlatformLoginResult.Success(
			new PlatformLoginResponse(
				accessToken.Token,
				"Bearer",
				accessToken.ExpiresAt,
				user.Id,
				user.Email!,
				user.FullName,
				roleCodes,
				rotation.Replacement.RawToken,

				rotation.Replacement.ExpiresAt));
		}

		public async Task<TenantLoginDiscoveryResult> LoginTenantAsync(
			TenantLoginRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if (string.IsNullOrWhiteSpace(request.Email) ||
				string.IsNullOrWhiteSpace(request.Password))
			{
				return TenantLoginDiscoveryResult.Failed(
					LoginFailure.InvalidCredentials);
			}

			var email = request.Email.Trim();

			var normalizedEmail =
				userManager.NormalizeEmail(email);

			var now = timeProvider.GetUtcNow();

			var candidates = await dbcontext.Users
				.Where(x =>
					x.TenantId != null &&
					x.NormalizedEmail == normalizedEmail &&
					!x.IsDeleted)
				.ToListAsync(cancellationToken);

			var validCandidates =
				new List<(User User, Tenant Tenant, IReadOnlyCollection<string> RoleCodes)>();

			foreach (var candidate in candidates)
			{
				if (candidate.TenantId is not Guid tenantId ||
					!CanSignIn(candidate))
				{
					continue;
				}

				var tenant = await dbcontext.Tenants
					.AsNoTracking()
					.SingleOrDefaultAsync(
						x => x.Id == tenantId,
						cancellationToken);

				if (tenant is null)
				{
					continue;
				}

				var tenantAvailable =
					tenant.Status == TenantStatusEnum.Active ||
					(
						tenant.Status == TenantStatusEnum.Trial &&
						tenant.TrialEndsAt.HasValue &&
						tenant.TrialEndsAt.Value > now
					);

				if (!tenantAvailable)
				{
					continue;
				}

				// Bước 1 chỉ xác thực email + mật khẩu. Không truy vấn hoặc
				// trả role/tenant option trước khi mật khẩu hợp lệ.
				var passwordResult =
					await signInManager.CheckPasswordSignInAsync(
						candidate,
						request.Password,
						lockoutOnFailure: false);

				if (!passwordResult.Succeeded)
				{
					continue;
				}

				var roleCodes = await dbcontext.UserRoles
					.AsNoTracking()
					.Where(x =>
						x.UserId == candidate.Id &&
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
					continue;
				}

				validCandidates.Add(
					(candidate, tenant, roleCodes));
			}

			if (validCandidates.Count == 0)
			{
				return TenantLoginDiscoveryResult.Failed(
					LoginFailure.InvalidCredentials);
			}

			var residentCandidates = validCandidates
				.Where(x => TenantLoginFlowPolicy.IsResidentOnly(x.RoleCodes))
				.ToList();
			var nonResidentCandidates = validCandidates
				.Where(x => !TenantLoginFlowPolicy.IsResidentOnly(x.RoleCodes))
				.ToList();
			var loginDecision = TenantLoginFlowPolicy.Resolve(
				validCandidates.Select(x => x.RoleCodes).ToArray());

			// Tài khoản Resident chưa từng đặt mật khẩu mới phải đổi mật khẩu
			// trước khi có access token. Chỉ bỏ qua chọn tenant khi email +
			// mật khẩu tạm xác định duy nhất một Resident.
			if (loginDecision == TenantLoginFlowDecision.SelectTenant &&
				residentCandidates.Count == 1 &&
				nonResidentCandidates.Count == 0 &&
				residentCandidates[0].User.FirstPasswordSetAt is null)
			{
				var firstLogin = residentCandidates[0];
				var challenge = await passwordChangeChallengeService.IssueAsync(
					new Data.Entities.SchemaIdentity.PasswordChangeChallenge
					{
						UserId = firstLogin.User.Id,
						TenantId = firstLogin.Tenant.Id
					},
					cancellationToken);

				return TenantLoginDiscoveryResult.Success(
					new TenantLoginDiscoveryResponse(
						TenantLoginNextStep.ChangePassword,
						null,
						Array.Empty<TenantLoginOptionResponse>(),
						new PasswordChangeChallengeResponse(
							challenge.RawToken,
							challenge.ExpiresAt,
							firstLogin.User.Id,
							firstLogin.User.Email!,
							firstLogin.User.FullName,
							firstLogin.Tenant.Id,
							firstLogin.Tenant.LegalName,
							firstLogin.Tenant.Slug)));
			}

			// Resident luôn phải chọn tenant, kể cả chỉ có một tenant.
			if (loginDecision == TenantLoginFlowDecision.SelectTenant)
			{
				var tenantOptions = residentCandidates
					.Select(x =>
						new TenantLoginOptionResponse(
							x.Tenant.Id,
							x.Tenant.LegalName,
							x.Tenant.Slug))
					.ToArray();

				return TenantLoginDiscoveryResult.Success(
					new TenantLoginDiscoveryResponse(
						TenantLoginNextStep.SelectTenant,
						null,
						tenantOptions));
			}

			// Non-resident chỉ được đăng nhập một bước khi email + mật khẩu
			// xác định duy nhất một tài khoản tenant.
			if (loginDecision != TenantLoginFlowDecision.IssueAccessToken ||
				nonResidentCandidates.Count != 1)
			{
				return TenantLoginDiscoveryResult.Failed(
					LoginFailure.InvalidCredentials);
			}

			var selectedCandidate = nonResidentCandidates[0];

			var refreshToken = await refreshTokenService.IssueAsync(
				selectedCandidate.User.Id,
				RoleScopeEnum.Tenant,
				selectedCandidate.Tenant.Id,
				cancellationToken);

			var accessToken =
				jwtTokenService.CreateAccessToken(
					selectedCandidate.User,
					RoleScopeEnum.Tenant,
					selectedCandidate.RoleCodes,
					refreshToken.SessionId);

			var response = new TenantAccessTokenResponse(
				accessToken.Token,
				"Bearer",
				accessToken.ExpiresAt,
				selectedCandidate.User.Id,
				selectedCandidate.User.Email!,
				selectedCandidate.User.FullName,
				selectedCandidate.Tenant.Id,
				selectedCandidate.Tenant.Slug,
				selectedCandidate.RoleCodes,
				selectedCandidate.User.FirstPasswordSetAt is null,
				refreshToken.RawToken,
				refreshToken.ExpiresAt);

			return TenantLoginDiscoveryResult.Success(
				new TenantLoginDiscoveryResponse(
					TenantLoginNextStep.AccessTokenIssued,
					response,
					Array.Empty<TenantLoginOptionResponse>()));
		}

		public async Task<LogoutResult> LogoutCurrentSessionAsync(
			Guid userId,
			Guid sessionId,
			CancellationToken cancellationToken = default)
		{
			if (userId == Guid.Empty || sessionId == Guid.Empty)
			{
				return LogoutResult.Failed(LogoutFailure.SessionNotFound);
			}

			var userExists = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x => x.Id == userId && !x.IsDeleted, cancellationToken);

			if (!userExists)
			{
				return LogoutResult.Failed(LogoutFailure.UserNotFound);
			}

			await refreshTokenService.RevokeSessionAsync(
				userId,
				sessionId,
				"logout",
				cancellationToken);

			return LogoutResult.Success();
		}

		private static bool CanSignIn(User user)
		{
			return !user.IsDeleted &&
				user.Status == UserStatusEnum.Active &&
				user.EmailConfirmed;
		}

		public async Task<TenantLoginResult> SelectTenantAsync(
			SelectTenantLoginRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if (request.TenantId == Guid.Empty ||
				string.IsNullOrWhiteSpace(request.Email) ||
				string.IsNullOrWhiteSpace(request.Password))
			{
				return TenantLoginResult.Failed(
					LoginFailure.TenantSelectionInvalid);
			}

			var normalizedEmail =
				userManager.NormalizeEmail(request.Email.Trim());

			var now = timeProvider.GetUtcNow();

			var user = await dbcontext.Users
				.SingleOrDefaultAsync(
					x =>
						x.TenantId == request.TenantId &&
						x.NormalizedEmail == normalizedEmail &&
						!x.IsDeleted,
					cancellationToken);

		if (user is null ||
			!CanSignIn(user) ||
			user.FirstPasswordSetAt is null)
			{
				return TenantLoginResult.Failed(
					LoginFailure.TenantSelectionInvalid);
			}

			var tenant = await dbcontext.Tenants
				.AsNoTracking()
				.SingleOrDefaultAsync(
					x => x.Id == request.TenantId,
					cancellationToken);

			if (tenant is null)
			{
				return TenantLoginResult.Failed(
					LoginFailure.TenantSelectionInvalid);
			}

			var tenantAvailable =
				tenant.Status == TenantStatusEnum.Active ||
				(
					tenant.Status == TenantStatusEnum.Trial &&
					tenant.TrialEndsAt.HasValue &&
					tenant.TrialEndsAt.Value > now
				);

			if (!tenantAvailable)
			{
				return TenantLoginResult.Failed(
					LoginFailure.TenantUnavailable);
			}

			var passwordResult =
				await signInManager.CheckPasswordSignInAsync(
					user,
					request.Password,
					lockoutOnFailure: true);

			if (passwordResult.IsLockedOut)
			{
				return TenantLoginResult.Failed(
					LoginFailure.LockedOut);
			}

			if (!passwordResult.Succeeded)
			{
				return TenantLoginResult.Failed(
					LoginFailure.InvalidCredentials);
			}

			var roleCodes = await dbcontext.UserRoles
				.AsNoTracking()
				.Where(x =>
					x.UserId == user.Id &&
					x.Scope == RoleScopeEnum.Tenant &&
					x.TenantId == request.TenantId &&
					x.RevokedAt == null &&
					x.Role.Scope == RoleScopeEnum.Tenant &&
					x.Role.TenantId == request.TenantId &&
					!x.Role.IsDeleted)
				.Select(x => x.Role.Code)
				.Distinct()
				.OrderBy(x => x)
				.ToListAsync(cancellationToken);

			if (!TenantLoginFlowPolicy.IsResidentOnly(roleCodes))
			{
				return TenantLoginResult.Failed(
					LoginFailure.TenantSelectionInvalid);
			}

			var refreshToken = await refreshTokenService.IssueAsync(
				user.Id,
				RoleScopeEnum.Tenant,
				tenant.Id,
				cancellationToken);

			var accessToken = jwtTokenService.CreateAccessToken(
				user,
				RoleScopeEnum.Tenant,
				roleCodes,
				refreshToken.SessionId);

			return TenantLoginResult.Success(
				new TenantAccessTokenResponse(
					accessToken.Token,
					"Bearer",
					accessToken.ExpiresAt,
					user.Id,
					user.Email!,
					user.FullName,
					tenant.Id,
					tenant.Slug,
					roleCodes,
					user.FirstPasswordSetAt is null,
					refreshToken.RawToken,
					refreshToken.ExpiresAt));
		}

		public async Task<TenantLoginResult> RefreshTenantAsync(
			RefreshTokenRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			var rotation = await refreshTokenService.RotateAsync(
				request.RefreshToken,
				RoleScopeEnum.Tenant,
				null,
				cancellationToken);

			if (rotation is null || rotation.TenantId is not Guid tenantId)
			{
				return TenantLoginResult.Failed(
					LoginFailure.InvalidRefreshToken);
			}

			var user = await dbcontext.Users
				.SingleOrDefaultAsync(x =>
					x.Id == rotation.UserId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
					cancellationToken);

			var tenant = await dbcontext.Tenants
				.AsNoTracking()
				.SingleOrDefaultAsync(x => x.Id == tenantId, cancellationToken);

			if (user is null || !CanSignIn(user) || tenant is null)
			{
				return TenantLoginResult.Failed(
					LoginFailure.AccountUnavailable);
			}

			var now = timeProvider.GetUtcNow();
			var tenantAvailable =
				tenant.Status == TenantStatusEnum.Active ||
				(tenant.Status == TenantStatusEnum.Trial &&
				 tenant.TrialEndsAt.HasValue &&
				 tenant.TrialEndsAt.Value > now);

			if (!tenantAvailable)
			{
				return TenantLoginResult.Failed(
					LoginFailure.TenantUnavailable);
			}

			var roleCodes = await dbcontext.UserRoles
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
				return TenantLoginResult.Failed(
					LoginFailure.NoActiveRole);
			}

			var accessToken = jwtTokenService.CreateAccessToken(
				user,
				RoleScopeEnum.Tenant,
				roleCodes,
				rotation.Replacement.SessionId);

			return TenantLoginResult.Success(
			new TenantAccessTokenResponse(
				accessToken.Token,
				"Bearer",
				accessToken.ExpiresAt,
				user.Id,
				user.Email!,
				user.FullName,
				tenant.Id,
				tenant.Slug,
				roleCodes,
				user.FirstPasswordSetAt is null,
				rotation.Replacement.RawToken,
				rotation.Replacement.ExpiresAt));
		}
	}
}
