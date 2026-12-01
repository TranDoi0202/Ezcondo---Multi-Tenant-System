namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public enum TenantManagementReportFailure
	{
		None,
		InvalidIdentity,
		InvalidPeriod,
		ReportNotFound,
		ReportAlreadySubmitted,
		DuplicateQuarter,
		InvalidManualValue,
		InvalidExpense,
		TenantNotOperational,
		OwnerNotFound,
		PersistenceFailure
	}
}
