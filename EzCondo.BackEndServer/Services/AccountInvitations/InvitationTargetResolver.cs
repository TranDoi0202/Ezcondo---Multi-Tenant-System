
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Email;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public sealed class InvitationTargetResolver(
		ApplicationDbContext dbcontext,
		ICurrentIdentityContext identityContext)
		: IInvitationTargetResolver
	{
		public async Task<ResolveInvitationTargetResult> ResolveAsync(
			AccountInvitationOperation operation, 
			Guid? routeTenantId, 
			CancellationToken cancellationToken = default)
		{
			var identity = identityContext.GetRequired();

			var definition = operation switch
			{
				AccountInvitationOperation.PlatformToTenantAdmin =>
					new InvitationDefinition(
						RoleScopeEnum.Platform,
						DbInitializer.PlatformAdminRoleCode,
						DbInitializer.TenantAdminRoleCode,
						InvitationRecipientType.TenantAdmin,
						false),

				AccountInvitationOperation.TenantAdminToManager =>
					new InvitationDefinition(
						RoleScopeEnum.Tenant,
						DbInitializer.TenantAdminRoleCode,
						DbInitializer.ManagerRoleCode,
						InvitationRecipientType.Manager,
						false),

				AccountInvitationOperation.ManagerToStaff =>
					new InvitationDefinition(
						RoleScopeEnum.Tenant,
						DbInitializer.ManagerRoleCode,
						DbInitializer.StaffRoleCode,
						InvitationRecipientType.Staff,
						false),

				AccountInvitationOperation.StaffToResident =>
					new InvitationDefinition(
						RoleScopeEnum.Tenant,
						DbInitializer.StaffRoleCode,
						DbInitializer.ResidentRoleCode,
						InvitationRecipientType.Resident,
						true),

				_ => null
			};

			if(definition is null)
			{
				return ResolveInvitationTargetResult.Failed(
					CreateAccountInvitationFailure.InvalidOperation);
			}

			Guid tenantId;

			if(definition.ActorScope == RoleScopeEnum.Platform)
			{
				if(identity.Scope != RoleScopeEnum.Platform ||
					identity.TenantId is not null ||
					routeTenantId is null)
				{
					return ResolveInvitationTargetResult.Failed(
						CreateAccountInvitationFailure.InvalidIdentity);
				}

				tenantId = routeTenantId.Value;
			}
			else
			{
				if(identity.Scope != RoleScopeEnum.Tenant ||
					identity.TenantId is null ||
					routeTenantId is not null)
				{
					return ResolveInvitationTargetResult.Failed(
						CreateAccountInvitationFailure.ActorNotAllowed);
				}

				tenantId = identity.TenantId.Value;
			}

			Guid? actorTenantId =
				definition.ActorScope == RoleScopeEnum.Tenant
					? tenantId
					: null;

			var actorAllowed = await dbcontext.UserRoles
				.Join(
					dbcontext.Roles,
					userRole => userRole.RoleId,
					role => role.Id,
					(userRole, role) => new
					{
						UserRole = userRole,
						Role = role
					})
				.AnyAsync(x =>
					x.UserRole.UserId == identity.UserId &&
					x.UserRole.Scope == definition.ActorScope &&
					x.UserRole.TenantId == actorTenantId &&
					x.UserRole.RevokedAt == null &&
					!x.Role.IsDeleted &&
					x.Role.Scope == definition.ActorScope &&
					x.Role.TenantId == actorTenantId &&
					x.Role.Code == definition.ActorRoleCode,
				cancellationToken);

			if (!actorAllowed)
			{
				return ResolveInvitationTargetResult.Failed(
					CreateAccountInvitationFailure.ActorNotAllowed);
			}

			var targetRole = await dbcontext.Roles
				.AsNoTracking()
				.SingleOrDefaultAsync(x =>
					x.Scope == RoleScopeEnum.Tenant &&
					x.TenantId == tenantId &&
					x.Code == definition.TargetRoleCode &&
					!x.IsDeleted,
				cancellationToken);

			if (targetRole is null)
			{
				return ResolveInvitationTargetResult.Failed(
					CreateAccountInvitationFailure.TargetRoleNotFound);
			}

			return ResolveInvitationTargetResult.Success(
				new InvitationTargetResolution(
					identity.UserId,
					tenantId,
					targetRole.Id,
					targetRole.Code,
					definition.RecipientType,
					definition.RequiresApartmentAndContract));
		}

		private sealed record InvitationDefinition(
			RoleScopeEnum ActorScope,
			string ActorRoleCode,
			string TargetRoleCode,
			InvitationRecipientType RecipientType,
			bool RequiresApartmentAndContract);
	}
}
