namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public enum UpdateTenantManagementReportFailure
	{
		None,
		InvalidIdentity,
		ReportNotFound,
		ReportNotDraft,
		InvalidManualValue,
		InvalidExpense,
		TenantNotOperational,
		PersistenceFailure,
		ConcurrencyConflict
	}
}
