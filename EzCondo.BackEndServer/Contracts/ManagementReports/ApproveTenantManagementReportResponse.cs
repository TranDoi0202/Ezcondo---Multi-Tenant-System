namespace EzCondo.BackEndServer.Contracts.ManagementReports
{
	public sealed record ApproveTenantManagementReportResponse
	(
		Guid ReportId,
		Guid TenantId,
		int Year,
		int Quarter,
		string Status,
		Guid ApprovedByOwnerId,
		DateTimeOffset ApprovedAt,
		bool NotificationCreated);
}
