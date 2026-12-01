namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public enum CreateAccountInvitationFailure
	{
		None,
		InvalidIdentity,
		InvalidOperation,
		TenantNotFound,
		TenantUnavailable,
		ActorNotAllowed,
		TargetRoleNotFound,
		TargetUserAlreadyActive,
		ActiveInvitationAlreadyExists,
		EmailAlreadyAssigned,
		PhoneAlreadyAssigned,
		CitizenIdAlreadyAssigned,
		ApartmentNotFound,
		ApartmentNotOccupied,
		ApartmentAlreadyHasResident,
		ContractNotFound,
		ContractApartmentMismatch,
		ContractNotActive,
		ContractAlreadyAssigned,
		ResidentBindingRequired,
		ConcurrencyConflict
	}
}
