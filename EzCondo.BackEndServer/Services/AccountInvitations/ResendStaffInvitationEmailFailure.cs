namespace EzCondo.BackEndServer.Services.AccountInvitations;

public enum ResendStaffInvitationEmailFailure
{
	None = 0,
	InvalidIdentity,
	ActorNotAllowed,
	TenantNotFound,
	TenantUnavailable,
	TargetRoleNotFound,
	StaffNotFound,
	StaffNotWorking,
	StaffAlreadyActivated,
	InvitationNotFound,
	PasswordResetFailed,
	ConcurrencyConflict,
	PersistenceFailure
}