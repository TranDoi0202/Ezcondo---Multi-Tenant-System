using EzCondo.BackEndServer.Infrastructure.Email;

namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public sealed record InvitationTargetResolution
	(
		Guid ActorId,
		Guid TenantId,
		Guid TargetRoleId,
		string TargetRoleCode,
		InvitationRecipientType RecipientType,
		bool RequiresApartmentAndContract);
}
