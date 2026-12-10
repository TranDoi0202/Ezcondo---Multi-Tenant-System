namespace EzCondo.BackEndServer.Services.AccountInvitations;

public enum ResendManagerInvitationEmailFailure
{
	None = 0,
	InvalidIdentity,
	ActorNotAllowed,
	TenantNotFound,
	TenantUnavailable,
	TargetRoleNotFound,
	ManagerNotFound,
	ManagerNotWorking,
	ManagerAlreadyActivated,
	InvitationNotFound,
	InvitationUnavailable,
	PasswordResetFailed,
	ConcurrencyConflict,
	PersistenceFailure
}