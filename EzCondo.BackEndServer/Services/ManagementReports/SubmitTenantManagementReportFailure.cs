namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public enum SubmitTenantManagementReportFailure
	{
		None,
		InvalidIdentity,
		ReportNotFound,
		ReportAlreadySubmitted,
		ReportNotDraft,
		TenantNotOperational,
		OwnerNotFound,
		ConcurrencyConflict,
		PersistenceFailure
	}
}
