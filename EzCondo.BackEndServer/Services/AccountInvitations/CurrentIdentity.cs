using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public sealed record CurrentIdentity
	(
		Guid UserId,
		RoleScopeEnum Scope,
		Guid? TenantId);
}
