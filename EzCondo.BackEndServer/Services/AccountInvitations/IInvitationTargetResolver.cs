namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public interface IInvitationTargetResolver
	{
		Task<ResolveInvitationTargetResult> ResolveAsync(
			AccountInvitationOperation operation,
			Guid? routeTenantId,
			CancellationToken cancellationToken = default);
	}
}
