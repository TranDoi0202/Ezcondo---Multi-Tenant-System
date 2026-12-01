using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Infrastructure.Authentication;

public sealed class PermissionAuthorizationHandler(
	ApplicationDbContext dbContext)
	: AuthorizationHandler<PermissionRequirement>
{
	protected override async Task HandleRequirementAsync(
		AuthorizationHandlerContext context,
		PermissionRequirement requirement)
	{
		if (context.User.Identity?.IsAuthenticated != true)
		{
			return;
		}

		var userIdValue = context.User.FindFirstValue(
			AppClaimTypes.Subject);

		var scope = context.User.FindFirstValue(
			AppClaimTypes.Scope);

		if (!Guid.TryParse(userIdValue, out var userId))
		{
			return;
		}

		if (string.Equals(
				scope,
				"platform",
				StringComparison.OrdinalIgnoreCase))
		{
			if (!requirement.PermissionCode.StartsWith(
					"platform.",
					StringComparison.OrdinalIgnoreCase))
			{
				return;
			}

			if (await HasPlatformPermissionAsync(
					userId,
					requirement.PermissionCode))
			{
				context.Succeed(requirement);
			}

			return;
		}

		if (!string.Equals(
				scope,
				"tenant",
				StringComparison.OrdinalIgnoreCase))
		{
			return;
		}

		var tenantIdValue = context.User.FindFirstValue(
			AppClaimTypes.TenantId);

		if (!Guid.TryParse(tenantIdValue, out var tenantId))
		{
			return;
		}

		if (!requirement.PermissionCode.StartsWith(
				"tenant.",
				StringComparison.OrdinalIgnoreCase))
		{
			return;
		}

		if (await HasTenantPermissionAsync(
				userId,
				tenantId,
				requirement.PermissionCode))
		{
			context.Succeed(requirement);
		}
	}

	private Task<bool> HasPlatformPermissionAsync(
		Guid userId,
		string permissionCode)
	{
		return dbContext.UserRoles
			.AsNoTracking()
			.AnyAsync(userRole =>
				userRole.UserId == userId &&
				userRole.Scope == RoleScopeEnum.Platform &&
				userRole.TenantId == null &&
				userRole.RevokedAt == null &&

				userRole.User.TenantId == null &&
				!userRole.User.IsDeleted &&
				userRole.User.Status == UserStatusEnum.Active &&

				userRole.Role.Scope == RoleScopeEnum.Platform &&
				userRole.Role.TenantId == null &&
				!userRole.Role.IsDeleted &&

				userRole.Role.RolePermissions.Any(rolePermission =>
					rolePermission.Scope == RoleScopeEnum.Platform &&
					rolePermission.PermissionCode == permissionCode));
	}

	private Task<bool> HasTenantPermissionAsync(
		Guid userId,
		Guid tenantId,
		string permissionCode)
	{
		return dbContext.UserRoles
			.AsNoTracking()
			.AnyAsync(userRole =>
				userRole.UserId == userId &&
				userRole.Scope == RoleScopeEnum.Tenant &&
				userRole.TenantId == tenantId &&
				userRole.RevokedAt == null &&

				userRole.User.TenantId == tenantId &&
				!userRole.User.IsDeleted &&
				userRole.User.Status == UserStatusEnum.Active &&

				userRole.Role.Scope == RoleScopeEnum.Tenant &&
				userRole.Role.TenantId == tenantId &&
				!userRole.Role.IsDeleted &&

				userRole.Role.RolePermissions.Any(rolePermission =>
					rolePermission.Scope == RoleScopeEnum.Tenant &&
					rolePermission.PermissionCode == permissionCode));
	}
}