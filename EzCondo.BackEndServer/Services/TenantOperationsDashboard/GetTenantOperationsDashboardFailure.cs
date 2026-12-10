namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard;

public enum GetTenantOperationsDashboardFailure
{
	None,
	InvalidIdentity,
	TenantNotOperational,
	SnapshotInvalid,
	PersistenceFailure
}