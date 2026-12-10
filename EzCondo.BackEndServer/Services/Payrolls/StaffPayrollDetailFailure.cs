namespace EzCondo.BackEndServer.Services.Payrolls;

public enum StaffPayrollDetailFailure
{
	None = 0,
	InvalidRequest,
	InvalidIdentity,
	TenantNotOperational,
	NotFound,
	PersistenceFailure
}
