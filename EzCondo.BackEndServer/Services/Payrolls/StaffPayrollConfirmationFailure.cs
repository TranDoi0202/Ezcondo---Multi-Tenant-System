namespace EzCondo.BackEndServer.Services.Payrolls;

public enum StaffPayrollConfirmationFailure
{
	None,
	InvalidRequest,
	InvalidIdentity,
	Forbidden,
	TenantNotOperational,
	NotFound,
	NotReviewable,
	VersionConflict,
	PersistenceFailure
}
