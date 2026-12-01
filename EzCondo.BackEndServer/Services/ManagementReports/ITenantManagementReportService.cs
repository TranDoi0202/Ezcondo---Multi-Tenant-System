using EzCondo.BackEndServer.Contracts.ManagementReports;

namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public interface ITenantManagementReportService
	{
		Task<CreateTenantManagementReportResult> CreateDraftAsync(
			CreateTenantManagementReportRequest request,
			CancellationToken cancellationToken = default);

		Task<UpdateTenantManagementReportResult> UpdateDraftAsync(
			Guid reportId,
			UpdateTenantManagementReportRequest request,
			CancellationToken cancellationToken = default);

		Task<SubmitTenantManagementReportResult> SubmitAsync(
			Guid reportId,
			CancellationToken cancellationToken = default);

		Task<CreateTenantManagementReportResult> GetAsync(
			Guid reportId,
			CancellationToken cancellationToken = default);
	}
}
