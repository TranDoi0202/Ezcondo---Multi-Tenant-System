using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public sealed class CurrentIdentityContext(
		IHttpContextAccessor httpContextAccessor)
		: ICurrentIdentityContext
	{
		public CurrentIdentity GetRequired()
		{
			var principal = httpContextAccessor.HttpContext?.User;

			var subject = principal?.FindFirstValue(AppClaimTypes.Subject);
			
			var scope = principal?.FindFirstValue(AppClaimTypes.Scope);
			
			var tenantIdValue = principal?.FindFirstValue(AppClaimTypes.TenantId);

			if(!Guid.TryParse(subject, out var userId))
			{
				throw new UnauthorizedAccessException(
					"Không xác định được Id người dùng.");
			}

			var parsedScope = scope switch
			{
				"platform" => RoleScopeEnum.Platform,
				"tenant" => RoleScopeEnum.Tenant,
				_ => throw new UnauthorizedAccessException(
					"Scope không hợp lệ.")
			};

			Guid? tenantId = null;

			if (!string.IsNullOrWhiteSpace(tenantIdValue))
			{
				if(!Guid.TryParse(tenantIdValue, out var parsedTenantId))
				{
					throw new UnauthorizedAccessException(
						"TenantId không hợp lệ.");
				}

				tenantId = parsedTenantId;
			}

			if(parsedScope == RoleScopeEnum.Tenant &&
				tenantId is null)
			{
				throw new UnauthorizedAccessException(
					"Tenant scope nhưng thiếu TenantId.");
			}

			return new CurrentIdentity(userId, parsedScope, tenantId);
		}
	}
}
