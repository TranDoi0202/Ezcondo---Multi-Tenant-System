using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Infrastructure.Authentication
{
	public sealed class JwtBearerEventsHandler(
		UserManager<User> userManager,
		ApplicationDbContext dbcontext,
		TimeProvider timeProvider)
		: JwtBearerEvents
	{
		public override async Task TokenValidated(
			TokenValidatedContext context)
		{
			var principal = context.Principal;

			var subject = principal?.FindFirstValue(
				AppClaimTypes.Subject);

			var tokenSecurityStamp = principal?.FindFirstValue(AppClaimTypes.SecurityStamp);
			var tokenSessionId = principal?.FindFirstValue(AppClaimTypes.SessionId);

			if(!Guid.TryParse(subject, out var userId) ||
				string.IsNullOrWhiteSpace(tokenSecurityStamp) ||
				!Guid.TryParse(tokenSessionId, out var sessionId))
			{
				context.Fail(
					"Token không chứa thông tin người dùng hợp lệ.");
				return;
			}
			var user = await userManager.FindByIdAsync(userId.ToString());

			if(user is null ||
				user.IsDeleted ||
				user.Status != UserStatusEnum.Active)
			{
				context.Fail("Tài khoản không còn hoạt động.");
				return;
			}

			if(!string.Equals(
				user.SecurityStamp,
				tokenSecurityStamp,
				StringComparison.Ordinal))
			{
				context.Fail("Token đã bị thu hồi.");
				return;
			}

			var scope = principal?.FindFirstValue(AppClaimTypes.Scope);
			var now = timeProvider.GetUtcNow();

			if(scope == "platform")
			{
				if(user.TenantId is not null)
				{
					context.Fail("Platform token không khớp tài khoản.");
					return;
				}

				if (!await HasActiveSessionAsync(
					userId,
					sessionId,
					RoleScopeEnum.Platform,
					null,
					context.HttpContext.RequestAborted))
				{
					context.Fail("Phiên đăng nhập đã bị đăng xuất.");
					return;
				}

				if (!await HasActiveRoleAsync(//
					userId,
					RoleScopeEnum.Platform,
					null,
					context.HttpContext.RequestAborted))
				{
					context.Fail("Tài khoản không còn role Platform hoạt động.");
					return;
				}
				return;
			}

			if(scope != "tenant")
			{
				context.Fail("Token không có scope hợp lệ.");
				return;
			}

			var tenantIdValue = principal?.FindFirstValue(AppClaimTypes.TenantId);

			if(!Guid.TryParse(
				tenantIdValue, 
				out var tokenTenantId) ||
				user.TenantId != tokenTenantId)
			{
				context.Fail("Tenant context trong token không hợp lệ.");
				return;
			}

			if (!await HasActiveSessionAsync(
				userId,
				sessionId,
				RoleScopeEnum.Tenant,
				tokenTenantId,
				context.HttpContext.RequestAborted))
			{
				context.Fail("Phiên đăng nhập đã bị đăng xuất.");
				return;
			}

			var tenant = await dbcontext.Tenants
				.AsNoTracking()
				.SingleOrDefaultAsync(
				x => x.Id == tokenTenantId,
				context.HttpContext.RequestAborted);

			if(tenant is null)
			{
				context.Fail("Không tìm thấy tenant.");
				return;
			}

			var tenantIsAvailable =
				tenant.Status == TenantStatusEnum.Active ||
				(
					tenant.Status == TenantStatusEnum.Trial &&
					tenant.TrialEndsAt.HasValue &&
					tenant.TrialEndsAt.Value > now
				);

			if (!tenantIsAvailable)
			{
				context.Fail("Tenant không còn hoạt động.");
				return;
			}

			if (!await HasActiveRoleAsync(
				userId,
				RoleScopeEnum.Tenant,
				tokenTenantId,
				context.HttpContext.RequestAborted))
			{
				context.Fail("Tài khoản không còn role Tenant hoạt động.");
				return;
			}
		}

		private Task<bool> HasActiveRoleAsync(
			Guid userId,
			RoleScopeEnum scope,
			Guid? tenantId,
			CancellationToken cancellationToken)
		{
			return dbcontext.UserRoles
				.AsNoTracking()
				.AnyAsync(x =>
					x.UserId == userId &&
					x.Scope == scope &&
					x.TenantId == tenantId &&
					x.RevokedAt == null &&
					!x.Role.IsDeleted &&
					x.Role.Scope == scope &&
					x.Role.TenantId == tenantId,
					cancellationToken);
		}

		private Task<bool> HasActiveSessionAsync(
			Guid userId,
			Guid sessionId,
			RoleScopeEnum scope,
			Guid? tenantId,
			CancellationToken cancellationToken)
		{
			var now = timeProvider.GetUtcNow();

			return dbcontext.RefreshTokens
				.AsNoTracking()
				.AnyAsync(x =>
					x.UserId == userId &&
					x.SessionId == sessionId &&
					x.Scope == scope &&
					x.TenantId == tenantId &&
					x.RevokedAt == null &&
					x.ExpiresAt > now,
					cancellationToken);
		}
	}
}
