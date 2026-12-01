namespace EzCondo.BackEndServer.Contracts.ManagementReports
{
	public sealed record SubmitTenantManagementReportResponse
	(
		Guid ReportId,
		Guid TenantId,
		int Year,
		int Quarter,
		string Status,
		DateTimeOffset SubmittedAt,
		int NotificationRecipientCount,
		bool IsPartial);
}
