using EzCondo.BackEndServer.Contracts.Payrolls;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.Payrolls;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	public sealed class TenantPayrollController(
		IPayrollPeriodService payrollPeriodService,
		IStaffPayrollQueryService staffPayrollQueryService,
		IStaffPayrollConfirmationService staffPayrollConfirmationService)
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

		[HttpPost("api/tenant/payrolls/{payrollId:guid}/approve")]
		[Authorize(Policy = AuthPolicies.TenantPayrollApprove)]
		public async Task<ActionResult<PayrollApprovedResponse>> Approve(
			Guid payrollId,
			[FromBody] ApprovePayrollRequest request,
			CancellationToken cancellationToken)
		{
			var result = await payrollPeriodService.ApproveAsync(
				payrollId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				PayrollApproveFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = 400,
						Title = "invalid_payroll_approve_request",
						Detail = "Dữ liệu phê duyệt bảng lương không hợp lệ."
					}),

				PayrollApproveFailure.InvalidIdentity =>
					Forbid(),

				PayrollApproveFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				PayrollApproveFailure.PayrollNotFound =>
					NotFound(new ProblemDetails
					{
						Status = 404,
						Title = "payroll_not_found",
						Detail = "Không tìm thấy kỳ lương."
					}),

				PayrollApproveFailure.PayrollAlreadyApproved =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_already_approved",
						Detail = "Kỳ lương đã được Chủ chung cư phê duyệt."
					}),

				PayrollApproveFailure.PayrollNotPendingApproval =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_not_pending_approval",
						Detail =
							"Chỉ kỳ lương đang chờ Chủ chung cư phê duyệt " +
							"mới được phê duyệt."
					}),

				PayrollApproveFailure.DetailsNotSubmittedForApproval =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_details_not_submitted",
						Detail =
							"Tất cả bảng lương nhân viên phải ở trạng thái " +
							"đã trình Chủ chung cư phê duyệt."
					}),

				PayrollApproveFailure.ManagerRecipientNotFound =>
					UnprocessableEntity(new ProblemDetails
					{
						Status = 422,
						Title = "manager_recipient_not_found",
						Detail =
							"Không tìm thấy Quản lý nhận thông báo phê duyệt."
					}),

				PayrollApproveFailure.VersionConflict =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "payroll_version_conflict",
						Detail =
							"Kỳ lương đã thay đổi. Vui lòng tải lại dữ liệu."
					}),

				PayrollApproveFailure.PersistenceFailure =>
					Problem(
						statusCode: 500,
						title: "payroll_approval_failed",
						detail: "Không thể phê duyệt kỳ lương."),

				_ =>
					Problem(
						statusCode: 500,
						title: "payroll_approval_failed",
						detail: "Không thể phê duyệt kỳ lương.")
			};
		}

		[HttpGet("api/tenant/payroll-entries/me")]
		[Authorize(Policy = AuthPolicies.TenantOwnPayrollRead)]
		[ProducesResponseType<OwnPayrollListResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<OwnPayrollListResponse>> GetOwnList(
			[FromQuery] GetOwnPayrollListRequest request,
			CancellationToken cancellationToken)
		{
			var result = await staffPayrollQueryService.GetOwnListAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				StaffPayrollListFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_own_payroll_query",
						Detail = "Tham số phân trang hoặc năm tra cứu không hợp lệ."
					}),

				StaffPayrollListFailure.InvalidIdentity =>
					Unauthorized(),

				StaffPayrollListFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				StaffPayrollListFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "own_payroll_list_failed",
						detail: "Không thể tải danh sách bảng lương cá nhân."),

				_ =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "own_payroll_list_failed",
						detail: "Không thể tải danh sách bảng lương cá nhân.")
			};
		}

		[HttpGet("api/tenant/payroll-entries/me/{payrollDetailId:guid}")]
		[Authorize(Policy = AuthPolicies.TenantOwnPayrollRead)]
		[ProducesResponseType<OwnPayrollDetailResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<OwnPayrollDetailResponse>> GetOwnDetail(
			Guid payrollDetailId,
			CancellationToken cancellationToken)
		{
			var result = await staffPayrollQueryService.GetOwnDetailAsync(
				payrollDetailId,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				StaffPayrollDetailFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_own_payroll_detail_id",
						Detail = "Mã phiếu lương không hợp lệ."
					}),

				StaffPayrollDetailFailure.InvalidIdentity =>
					Unauthorized(),

				StaffPayrollDetailFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				StaffPayrollDetailFailure.NotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "own_payroll_detail_not_found",
						Detail = "Không tìm thấy phiếu lương."
					}),

				_ =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "own_payroll_detail_failed",
						detail: "Không thể tải chi tiết phiếu lương.")
			};
		}

		[HttpPost("api/tenant/payroll-entries/me/{payrollDetailId:guid}/confirm")]
		[Authorize(Policy = AuthPolicies.TenantOwnPayrollConfirm)]
		[ProducesResponseType<PayrollDetailConfirmedResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<PayrollDetailConfirmedResponse>> ConfirmOwnPayroll(
			Guid payrollDetailId,
			[FromBody] ConfirmOwnPayrollRequest request,
			CancellationToken cancellationToken)
		{
			var result = await staffPayrollConfirmationService.ConfirmOwnAsync(
				payrollDetailId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				StaffPayrollConfirmationFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_payroll_confirmation_request",
						Detail = "Phiên bản bảng lương không hợp lệ."
					}),

				StaffPayrollConfirmationFailure.InvalidIdentity =>
					Unauthorized(),

				StaffPayrollConfirmationFailure.Forbidden =>
					Forbid(),

				StaffPayrollConfirmationFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				StaffPayrollConfirmationFailure.NotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "own_payroll_detail_not_found",
						Detail = "Không tìm thấy phiếu lương của bạn."
					}),

				StaffPayrollConfirmationFailure.NotReviewable =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "payroll_detail_not_reviewable",
						Detail = "Phiếu lương không còn ở trạng thái chờ xác nhận."
					}),

				StaffPayrollConfirmationFailure.VersionConflict =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "payroll_version_conflict",
						Detail = "Bảng lương đã thay đổi. Vui lòng tải lại dữ liệu."
					}),

				StaffPayrollConfirmationFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "payroll_confirmation_failed",
						detail: "Không thể lưu xác nhận bảng lương."),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "payroll_confirmation_failed",
					detail: "Không thể xác nhận bảng lương.")
			};
		}

		[HttpGet("api/tenant/payrollsList")]
		[Authorize(Policy = AuthPolicies.TenantPayrollRead)]
		public async Task<ActionResult<PayrollListResponse>> List(
			[FromQuery] GetPayrollListRequest request,
			CancellationToken cancellationToken)
		{
			var result = await payrollPeriodService.ListAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				PayrollReadFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = 400,
						Title = "invalid_payroll_query",
						Detail = "Tham số truy vấn kỳ lương không hợp lệ."
					}),

				PayrollReadFailure.InvalidIdentity =>
					Unauthorized(),

				PayrollReadFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				PayrollReadFailure.PersistenceFailure =>
					Problem(
						statusCode: 500,
						title: "payroll_list_failed",
						detail: "Không thể tải danh sách kỳ lương."),

				_ => Problem(
					statusCode: 500,
					title: "payroll_list_failed",
					detail: "Không thể tải danh sách kỳ lương.")
			};
		}

		[HttpGet("api/tenant/payrollsDetail/{payrollId:guid}")]
		[Authorize(Policy = AuthPolicies.TenantPayrollRead)]
		public async Task<ActionResult<PayrollReadResponse>> Get(
			Guid payrollId,
			CancellationToken cancellationToken)
		{
			var result = await payrollPeriodService.GetAsync(
				payrollId,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				PayrollReadFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = 400,
						Title = "invalid_payroll_id",
						Detail = "Mã kỳ lương không hợp lệ."
					}),

				PayrollReadFailure.InvalidIdentity =>
					Unauthorized(),

				PayrollReadFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = 409,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				PayrollReadFailure.PayrollNotFound =>
					NotFound(new ProblemDetails
					{
						Status = 404,
						Title = "payroll_not_found",
						Detail = "Không tìm thấy kỳ lương."
					}),

				PayrollReadFailure.PersistenceFailure =>
					Problem(
						statusCode: 500,
						title: "payroll_read_failed",
						detail: "Không thể đọc kỳ lương."),

				_ => Problem(
					statusCode: 500,
					title: "payroll_read_failed",
					detail: "Không thể đọc kỳ lương.")
			};
		}
	}
}
