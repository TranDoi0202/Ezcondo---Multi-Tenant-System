using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Infrastructure.Email;

namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public interface IInvitationDeliveryService
	{
		Task DeliverAsync(
			Invitation invitation,
			InvitationEmailMessage message,
			CancellationToken cancellationToken = default);
	}
}
