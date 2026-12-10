namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public enum ApproveTenantManagementReportFailure
	{
		None,
		InvalidIdentity,
		TenantNotOperational,
		ReportNotFound,
		ReportNotSubmitted,
		ReportAlreadyApproved,
		ManagerRecipientNotFound,
		ConcurrencyConflict,
		PersistenceFailure
	}
}
