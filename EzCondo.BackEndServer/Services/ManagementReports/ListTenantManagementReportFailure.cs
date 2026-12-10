namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public enum ListTenantManagementReportFailure
	{
		None,
		InvalidIdentity,
		InvalidRequest,
		TenantNotOperational,
		PersistenceFailure
	}
}