namespace EzCondo.BackEndServer.Services.AccountInvitations;

public enum StaffProfileFailure
{
	None = 0,
	InvalidRequest,
	InvalidIdentity,
	ActorNotAllowed,
	TenantNotFound,
	TenantUnavailable,
	TargetRoleNotFound,
	ActiveInvitationAlreadyExists,
	EmailAlreadyAssigned,
	PhoneAlreadyAssigned,
	CitizenIdAlreadyAssigned,
	ConcurrencyConflict,
	PersistenceFailure
}