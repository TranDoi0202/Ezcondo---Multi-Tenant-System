namespace EzCondo.BackEndServer.Contracts.ManagementReports
{
	public sealed record GetTenantManagementReportListRequest
	(
		int? Year = null,
		int? Quarter = null,
		int PageNumber = 1,
		int PageSize = 20);
}
