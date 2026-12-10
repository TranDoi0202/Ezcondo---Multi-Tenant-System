namespace EzCondo.BackEndServer.Services.AccountInvitations;

public enum ManagerProfileFailure
{
	None = 0,
	InvalidRequest,
	InvalidIdentity,
	ActorNotAllowed,
	TenantNotFound,
	TenantUnavailable,
	TargetRoleNotFound,
	ManagerAlreadyExists,
	ActiveInvitationAlreadyExists,
	EmailAlreadyAssigned,
	PhoneAlreadyAssigned,
	CitizenIdAlreadyAssigned,
	ConcurrencyConflict,
	PersistenceFailure
}
