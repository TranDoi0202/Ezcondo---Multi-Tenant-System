namespace EzCondo.BackEndServer.Services.Payrolls;

public enum StaffPayrollListFailure
{
	None = 0,
	InvalidRequest,
	InvalidIdentity,
	TenantNotOperational,
	PersistenceFailure
}
