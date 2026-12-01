namespace EzCondo.BackEndServer.Contracts.ManagementReports
{
	public sealed record CreateTenantManagementReportRequest
	(
		int year,
		int Quarter);
}
