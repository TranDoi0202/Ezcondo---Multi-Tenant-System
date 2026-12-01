namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public enum CreateTenantManagementReportFailure
	{
		None,
		InvalidIdentity,
		InvalidPeriod,
		DuplicateQuarter,
		TenantNotOperational,
		PersistenceFailure
	}
}
