namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public enum GetTenantManagementReportFailure
	{
		None,
		InvalidIdentity,
		ReportNotFound,
		TenantNotOperational,
		PersistenceFailure
	}
}
