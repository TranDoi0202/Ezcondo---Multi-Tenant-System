namespace EzCondo.BackEndServer.Services.Payrolls;

public enum PayrollReadFailure
{
	None = 0,
	InvalidRequest,
	InvalidIdentity,
	TenantNotOperational,
	PayrollNotFound,
	PersistenceFailure
}