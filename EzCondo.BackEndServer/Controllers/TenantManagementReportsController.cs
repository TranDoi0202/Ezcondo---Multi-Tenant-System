using EzCondo.BackEndServer.Contracts.ManagementReports;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.ManagementReports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Route("api/tenant/management-reports")]
	[Authorize(Policy = AuthPolicies.TenantScope)]
	public sealed class TenantManagementReportsController(
		ITenantManagementReportService service)
		: ControllerBase
	{
		[HttpPost]
		[Authorize(Policy = AuthPolicies.TenantManagementReportCreate)]
		[ProducesResponseType<TenantManagementReportResponse>(StatusCodes.Status201Created)]

		public async Task<ActionResult<TenantManagementReportResponse>> Create(
			[FromBody] CreateTenantManagementReportRequest request,
			CancellationToken cancellationToken)
		{
			var result = await service.CreateDraftAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Created(
					$"/api/tenant/management-reports/{result.Value!.Id}",
					result.Value);
			}

			return result.Failure switch
			{
				CreateTenantManagementReportFailure.InvalidIdentity =>
					Unauthorized(),

				CreateTenantManagementReportFailure.InvalidPeriod =>
					BadRequest(new ProblemDetails
					{
						Title = "invalid_report_period",
						Detail = "Năm hoặc quý báo cáo không hợp lệ."
					}),

				CreateTenantManagementReportFailure.DuplicateQuarter =>
					Conflict(new ProblemDetails
					{
						Title = "report_already_exists",
						Detail = "Báo cáo của quý này đã tồn tại."
					}),

				CreateTenantManagementReportFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không còn hoạt động."
					}),

				CreateTenantManagementReportFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "report_creation_failed",
						detail: "Không thể lưu báo cáo."),

				_ => Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "report_creation_failed",
						detail: "Không thể tạo báo cáo.")
			};
		}

		[HttpPut("{reportId:guid}")]
		[Authorize(Policy = AuthPolicies.TenantManagementReportUpdate)]
		public async Task<ActionResult<TenantManagementReportResponse>> Update(
			Guid reportId,
			[FromBody] UpdateTenantManagementReportRequest request,
			CancellationToken cancellationToken)
		{
			var result = await service.UpdateDraftAsync(
				reportId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				UpdateTenantManagementReportFailure.ReportNotFound =>
					NotFound(new ProblemDetails
					{
						Title = "report_not_found",
						Detail = "Không tìm thấy báo cáo."
					}),

				UpdateTenantManagementReportFailure.ReportNotDraft =>
					Conflict(new ProblemDetails
					{
						Title = "report_not_editable",
						Detail = "Chỉ được cập nhật báo cáo ở trạng thái nháp."
					}),

				UpdateTenantManagementReportFailure.InvalidManualValue =>
					BadRequest(new ProblemDetails
					{
						Title = "invalid_manual_value",
						Detail = "Giá trị thủ công không hợp lệ."
					}),

				UpdateTenantManagementReportFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không được phép cập nhật báo cáo."
					}),

				UpdateTenantManagementReportFailure.InvalidExpense =>
					BadRequest(new ProblemDetails
					{
						Title = "invalid_expense",
						Detail = "Thông tin khoản chi không hợp lệ."
					}),

				UpdateTenantManagementReportFailure.ConcurrencyConflict =>
					Conflict(new ProblemDetails
					{
						Title = "report_concurrency_conflict",
						Detail = "Báo cáo đã bị thay đổi bởi người dùng khác."
					}),

				UpdateTenantManagementReportFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "report_update_failed",
						detail: "Không thể lưu báo cáo."
					),

				UpdateTenantManagementReportFailure.InvalidIdentity =>
					Unauthorized(),

				_ => Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "report_update_failed",
						detail: "Không thể cập nhật báo cáo.")
			};
		}

		[HttpPost("{reportId:guid}/submit")]
		[Authorize(Policy = AuthPolicies.TenantManagementReportSubmit)]
		[ProducesResponseType<SubmitTenantManagementReportResponse>(StatusCodes.Status200OK)]
		public async Task<ActionResult<SubmitTenantManagementReportResponse>> Submit(
			Guid reportId,
			CancellationToken cancellationToken)
		{
			var result = await service.SubmitAsync(
				reportId,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				SubmitTenantManagementReportFailure.InvalidIdentity =>
					Unauthorized(),

				SubmitTenantManagementReportFailure.ReportNotFound =>
					NotFound(new ProblemDetails
					{
						Title = "report_not_found",
						Detail = "Không tìm thấy báo cáo."
					}),

				SubmitTenantManagementReportFailure.ReportAlreadySubmitted =>
					Conflict(new ProblemDetails
					{
						Title = "report_already_submitted",
						Detail = "Báo cáo này đã được gửi trước đó."
					}),

				SubmitTenantManagementReportFailure.ReportNotDraft =>
					Conflict(new ProblemDetails
					{
						Title = "report_not_editable",
						Detail = "Chỉ báo cáo ở trạng thái nháp mới được gửi."
					}),

				SubmitTenantManagementReportFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không được phép gửi báo cáo."
					}),

				SubmitTenantManagementReportFailure.OwnerNotFound =>
					Conflict(new ProblemDetails
					{
						Title = "tenant_admin_not_found",
						Detail = "Không tìm thấy tài khoản Chủ chung cư hoạt động."
					}),

				SubmitTenantManagementReportFailure.ConcurrencyConflict =>
					Conflict(new ProblemDetails
					{
						Title = "report_concurrency_conflict",
						Detail = "Báo cáo vừa bị thay đổi bởi người khác."
					}),

				SubmitTenantManagementReportFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "report_submission_failed",
						detail: "Không thể gửi báo cáo."),

				_ =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "report_submission_failed",
						detail: "Không thể gửi báo cáo.")
			};
		}
	}
}
