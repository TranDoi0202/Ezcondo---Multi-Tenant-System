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

		[HttpGet("tenant-admin/list")]
		[Authorize(Policy = AuthPolicies.TenantManagementReportRead)]
		[ProducesResponseType<TenantManagementReportListResponse>(StatusCodes.Status200OK)]
		public async Task<ActionResult<TenantManagementReportListResponse>> List(//
			[FromQuery] GetTenantManagementReportListRequest request,
			CancellationToken cancellationToken)
		{
			var result = await service.ListAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				ListTenantManagementReportFailure.InvalidIdentity =>
					Unauthorized(),

				ListTenantManagementReportFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Title = "invalid_report_query",
						Detail = "Tham số truy vấn báo cáo không hợp lệ."
					}),

				ListTenantManagementReportFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				ListTenantManagementReportFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "report_list_failed",
						detail: "Không thể tải danh sách báo cáo."),

				_ => Problem()
			};
		}

		[HttpGet("{reportId:guid}/report-detail")]
		[Authorize(Policy = AuthPolicies.TenantManagementReportRead)]
		[ProducesResponseType<TenantManagementReportResponse>(StatusCodes.Status200OK)]
		public async Task<ActionResult<TenantManagementReportResponse>> Get(
			Guid reportId,
			CancellationToken cancellationToken)
		{
			var result = await service.GetAsync(
				reportId,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				GetTenantManagementReportFailure.InvalidIdentity =>
					Unauthorized(),

				GetTenantManagementReportFailure.ReportNotFound =>
					NotFound(new ProblemDetails
					{
						Title = "report_not_found",
						Detail = "Không tìm thấy báo cáo."
					}),

				GetTenantManagementReportFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				GetTenantManagementReportFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "report_read_failed",
						detail: "Không thể tải báo cáo."),

				_ => Problem()
			};
		}

		[HttpPost("{reportId:guid}/approve")]
		[Authorize(Policy = AuthPolicies.TenantManagementReportApprove)]
		[ProducesResponseType<ApproveTenantManagementReportResponse>(StatusCodes.Status200OK)]
		public async Task<ActionResult<ApproveTenantManagementReportResponse>> Approve(
			Guid reportId,
			CancellationToken cancellationToken)
		{
			var result = await service.ApproveAsync(
				reportId,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				ApproveTenantManagementReportFailure.InvalidIdentity =>
					Unauthorized(),

				ApproveTenantManagementReportFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				ApproveTenantManagementReportFailure.ReportNotFound =>
					NotFound(new ProblemDetails
					{
						Title = "report_not_found",
						Detail = "Không tìm thấy báo cáo."
					}),

				ApproveTenantManagementReportFailure.ReportNotSubmitted =>
					Conflict(new ProblemDetails
					{
						Title = "report_not_submitted",
						Detail =
							"Chỉ báo cáo đã được Quản lý gửi mới được duyệt."
					}),

				ApproveTenantManagementReportFailure.ReportAlreadyApproved =>
					Conflict(new ProblemDetails
					{
						Title = "report_already_approved",
						Detail = "Báo cáo đã được duyệt trước đó."
					}),

				ApproveTenantManagementReportFailure.ManagerRecipientNotFound =>
					Conflict(new ProblemDetails
					{
						Title = "manager_recipient_not_found",
						Detail =
							"Không tìm thấy Quản lý đã gửi báo cáo."
					}),

				ApproveTenantManagementReportFailure.ConcurrencyConflict =>
					Conflict(new ProblemDetails
					{
						Title = "report_concurrency_conflict",
						Detail =
							"Báo cáo vừa được thay đổi bởi người dùng khác."
					}),

				ApproveTenantManagementReportFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "report_approval_failed",
						detail: "Không thể duyệt báo cáo."),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "report_approval_failed",
					detail: "Không thể duyệt báo cáo.")
			};
		}
	}
}
