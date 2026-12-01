using EzCondo.BackEndServer.Contracts.AccountInvitations;

namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public interface IAccountInvitationWorkflowService
	{
		Task<CreateAccountInvitationResult> CreateAsync(
			AccountInvitationOperation operation,
			Guid? routeTenantId,
			CreateAccountInvitationRequest request,
			CancellationToken cancellationToken = default);
	}
}
