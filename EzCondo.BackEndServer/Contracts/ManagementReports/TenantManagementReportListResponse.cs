namespace EzCondo.BackEndServer.Contracts.ManagementReports
{
	public sealed record TenantManagementReportListResponse
	(
		int PageNumber,
		int PageSize,
		int TotalCount,
		int TotalPages,
		IReadOnlyList<TenantManagementReportSummaryResponse> Items);
}
