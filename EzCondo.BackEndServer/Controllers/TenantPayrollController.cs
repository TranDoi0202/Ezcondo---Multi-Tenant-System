using EzCondo.BackEndServer.Contracts.Payrolls;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.Payrolls;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	public sealed class TenantPayrollController(
		IPayrollPeriodService payrollPeriodService)
		: ControllerBase
	{
		[HttpPost]
		[Route("api/tenant/payroll-periods")]
		[Authorize(Policy = AuthPolicies.TenantPayrollCreate)]
		public async Task<ActionResult<PayrollPeriodCreatedResponse>> Create(
			[FromBody] CreatePayrollPeriodRequest request,
			CancellationToken cancellationToken)
		{
			var result = await payrollPeriodService.CreateAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return StatusCode(
					StatusCodes.Status201Created,
					result.Value);
			}

			return result.Failure switch
			{
				PayrollCreateFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = 400,
						Title = "invalid_payroll_request",
						Detail = "Tháng lương không hợp lệ."
					}),

				PayrollCreateFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				PayrollCreateFailure.PayrollPeriodAlreadyExists =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_period_exists",
						Detail = "Kỳ lương của tháng này đã tồn tại."
					}),

				PayrollCreateFailure.MissingAttendanceData =>
					UnprocessableEntity(new
					{
						code = "missing_attendance_data",
						message = "Có nhân viên chưa có dữ liệu chấm công.",
						Issues = result.Issues
					}),

				PayrollCreateFailure.InvalidAttendanceData =>
					UnprocessableEntity(new ProblemDetails
					{
						Status = 422,
						Title = "invalid_attendance_data",
						Detail = "Số ngày chấm công nhập vào không hợp lệ."
					}),

				PayrollCreateFailure.NoEligibleStaff =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "no_eligible_staff",
						Detail = "Không có nhân viên đang làm việc đủ điều kiện."
					}),

				PayrollCreateFailure.StaffEmailNotFound =>
					UnprocessableEntity(new
					{
						code = "staff_email_missing",
						message = "Có nhân viên chưa có email hợp lệ.",
						issues = result.Issues
					}),

					PayrollCreateFailure.InvalidStaffSalary =>
						UnprocessableEntity(new
						{
							code = "staff_salary_missing",
							message = "Có nhân viên chưa được cấu hình lương.",
							issues = result.Issues
						}),

				PayrollCreateFailure.PersistenceFailure =>
					Problem(
						statusCode: 500,
						title: "payroll_creation_failed.",
						detail: "Không thể lưu kỳ lươngh."),

				PayrollCreateFailure.InvalidIdentity =>
					Unauthorized(),

				_ => Problem(
						statusCode: 500,
						title: "payroll_creation_failed",
						detail: "Không thể tạo kỳ lương.")
			};
		}

		[HttpPut("api/tenant/payrolls/{payrollId:guid}/details/{payrollDetailId:guid}")]
		[Authorize(Policy=AuthPolicies.TenantPayrollUpdate)]
		public async Task<ActionResult<PayrollDetailUpdatedResponse>> UpdateDetail(
			Guid payrollId,
			Guid payrollDetailId,
			[FromBody] UpdatePayrollDetailRequest request,
			CancellationToken cancellationToken)
		{
			var result = await payrollPeriodService.UpdateDetailAsync(
				payrollId,
				payrollDetailId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				PayrollDraftUpdateFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = 400,
						Title = "invalid_payroll_update_request",
						Detail = "Dữ liệu cập nhật bảng lương không hợp lệ."
					}),

				PayrollDraftUpdateFailure.InvalidIdentity =>
					Unauthorized(),
				
				PayrollDraftUpdateFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),
				
				PayrollDraftUpdateFailure.PayrollNotFound =>
					NotFound(new ProblemDetails
					{
						Status = 404,
						Title = "payroll_not_found",
						Detail = "Không tìm thấy kỳ lương."
					}),
				
				PayrollDraftUpdateFailure.PayrollDetailNotFound =>
					NotFound(new ProblemDetails
					{
						Status = 404,
						Title = "payroll_detail_not_found",
						Detail = "Không tìm thấy bảng lương nhân viên."
					}),
				
				PayrollDraftUpdateFailure.PayrollNotEditable =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_not_editable",
						Detail = "Kỳ lương đã được trình duyệt hoặc phát hành."
					}),
				
				PayrollDraftUpdateFailure.PayrollDetailStatusNotEditable =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_detail_status_not_editable",
						Detail = "Chỉ bảng lương ở trạng thái nháp hoặc " +
							"nhân viên đã xác nhận mới được cập nhật."
					}),
				
				PayrollDraftUpdateFailure.NetAmountNegative =>
					UnprocessableEntity(new ProblemDetails
					{
						Status = 422,
						Title = "net_amount_negative",
						Detail = "Tổng lương thực nhận không được âm."
					}),

				PayrollDraftUpdateFailure.VersionConflict =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_version_conflict",
						Detail = "Bảng lương đã được người khác cập nhật." +
						" Vui lòng tải lại dữ liệu."
					}),

				PayrollDraftUpdateFailure.PersistenceFailure =>
					Problem(
						statusCode: 500,
						title: "payroll_update_failed",
						detail: "Không thể lưu thay đổi bảng lương."),

				_=> Problem(
						statusCode: 500,
						title: "payroll_update_failed",
						detail: "Không thể cập nhật bảng lương.")
			};
		}

		[HttpPost(
			"api/tenant/payrolls/{payrollId:guid}/submit-for-approval")]
		[Authorize(Policy = AuthPolicies.TenantPayrollSubmit)]
		public async Task<ActionResult<PayrollSubmittedResponse>> SubmitForApproval(
			Guid payrollId,
			[FromBody] SubmitPayrollRequest request,
			CancellationToken cancellationToken)
		{
			var result = await payrollPeriodService.SubmitAsync(
				payrollId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				PayrollSubmitFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = 400,
						Title = "invalid_payroll_submit_request",
						Detail = "Dữ liệu trình bảng lương không hợp lệ."
					}),

				PayrollSubmitFailure.InvalidIdentity =>
					Unauthorized(),

				PayrollSubmitFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				PayrollSubmitFailure.PayrollNotFound =>
					NotFound(new ProblemDetails
					{
						Status = 404,
						Title = "payroll_not_found",
						Detail = "Không tìm thấy kỳ lương."
					}),

				PayrollSubmitFailure.PayrollNotSubmittable =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_not_submittable",
						Detail = "Kỳ lương được trình hoặc không còn trạng thái nháp."
					}),

				PayrollSubmitFailure.DetailsNotEmployeeConfirmed =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_detail_not_confirmed",
						Detail = "Tất cả bảng lương phải được Nhân viên xác nhận."
					}),

				PayrollSubmitFailure.TenantAdminNotFound =>
					UnprocessableEntity(new ProblemDetails
					{
						Status = 422,
						Title = "tenant_admin_not_found",
						Detail = "Không tìm thấy Chủ chung cư đang hoạt động."
					}),

				PayrollSubmitFailure.VersionConflict =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_version_conflict",
						Detail = "Kỳ lương đã được cập nhật. Vui lòng tải lại dữ liệu."
					}),

				PayrollSubmitFailure.PersistenceFailure =>
					Problem(
						statusCode: 500,
						title: "payroll_submit_failed",
						detail: "Không thể trình kỳ lương."),

				_ => Problem(
						statusCode: 500,
						title: "payroll_submit_failed",
						detail: "Không thể trình kỳ lương.")
			};
		}

		[HttpPost("api/tenant/payrolls/{payrollId:guid}/publish-draft")]
		[Authorize(Policy = AuthPolicies.TenantPayrollIssue)]
		public async Task<ActionResult<PayrollDraftPublishedResponse>> PublishDraft(
			Guid payrollId,
			[FromBody] PublicPayrollDraftRequest request,
			CancellationToken cancellationToken)
		{
			var result = await payrollPeriodService.PublishAsync(
				payrollId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				PayrollDraftPublishFailure.InvalidIdentity =>
					Unauthorized(),

				PayrollDraftPublishFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = 400,
						Title = "invalid_payroll_draft_publish_request",
						Detail = "Dữ liệu phát hành bảng lương nháp không hợp lệ."
					}),

				PayrollDraftPublishFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				PayrollDraftPublishFailure.PayrollNotFound =>
					NotFound(new ProblemDetails
					{
						Status = 404,
						Title = "payroll_not_found",
						Detail = "Không tìm thấy kỳ lương."
					}),

				PayrollDraftPublishFailure.PayrollNotDraft =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_not_draft",
						Detail = "Chỉ kỳ lương đang xử lý mới được phát hành nháp."
					}),

				PayrollDraftPublishFailure.NoPayrollDetails =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_has_no_details",
						Detail = "Kỳ lương chưa có bảng lương nhân viên."
					}),

				PayrollDraftPublishFailure.InvalDetailStatus =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "invalid_payroll_detail_status",
						Detail = "Có bảng lương không thuộc vòng đời bảng lương nháp."
					}),

				PayrollDraftPublishFailure.EmployeeNoteNotCleared =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "employee_note_not_cleared",
						Detail = "Quản lý phải xử lý và xóa ghi chú " +
								"của Nhân viên trước khi phát hành lại."
					}),

				PayrollDraftPublishFailure.StaffRecipientNotFound =>
					UnprocessableEntity(new ProblemDetails
					{
						Status = 422,
						Title = "staff_recipient_not_found",
						Detail = "Không xác định được tài khoản " +
								"Nhân viên nhận bảng lương."
					}),

				PayrollDraftPublishFailure.VersionConflict =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_version_conflict",
						Detail = "Kỳ lương đã được cập nhật. " +
								"Vui lòng tải lại dữ liệu."
					}),

				PayrollDraftPublishFailure.PersistenceFailure =>
					Problem(
						statusCode: 500,
						title: "payroll_draft_publish_failed",
						detail: "Không thể phát hành bảng lương nháp."),

				_=> Problem(
						statusCode: 500,
						title: "payroll_draft_publish_failed",
						detail: "Không thể phát hành bảng lương nháp.")
			};
		}
	}
}
