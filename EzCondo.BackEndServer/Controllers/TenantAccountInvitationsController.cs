using EzCondo.BackEndServer.Contracts.AccountInvitations;
using EzCondo.BackEndServer.Contracts.Managers;
using EzCondo.BackEndServer.Contracts.Staff;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Route("api/tenant/invitations")]
	public class TenantAccountInvitationsController(
		IAccountInvitationWorkflowService invitationService)
		: ControllerBase
	{
		[HttpPost("staff")]
		[Authorize(Policy = AuthPolicies.TenantStaffInvitationCreate)]
		[ProducesResponseType<StaffProfileResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType<StaffProfileResponse>(StatusCodes.Status202Accepted)]
		public async Task<ActionResult<StaffProfileResponse>> CreateStaff(
			[FromBody] CreateStaffProfileRequest request,
			CancellationToken cancellationToken)
		{
			var result =
				await invitationService.CreateStaffAsync(
					request,
					cancellationToken);

			if (result.IsSuccess)
			{
				var statusCode =
					result.Value!.InvitationStatus ==
					InvitationStatusEnum.Sent
						? StatusCodes.Status201Created
						: StatusCodes.Status202Accepted;

				return StatusCode(statusCode, result.Value);
			}

			return result.Failure switch
			{
				StaffProfileFailure.InvalidIdentity =>
					Unauthorized(),

				StaffProfileFailure.ActorNotAllowed =>
					Forbid(),

				StaffProfileFailure.TenantNotFound =>
					NotFound(CreateProblem(
						"tenant_not_found",
						"Không tìm thấy chung cư.")),

				StaffProfileFailure.TenantUnavailable =>
					Conflict(CreateProblem(
						"tenant_unavailable",
						"Chung cư hiện không khả dụng.")),

				StaffProfileFailure.TargetRoleNotFound =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "target_role_not_found",
						detail: "Role STAFF chưa được cấu hình."),

				StaffProfileFailure.ActiveInvitationAlreadyExists or
				StaffProfileFailure.EmailAlreadyAssigned or
				StaffProfileFailure.PhoneAlreadyAssigned or
				StaffProfileFailure.CitizenIdAlreadyAssigned =>
					Conflict(CreateProblem(
						"staff_profile_conflict",
						"Email, số điện thoại, CCCD hoặc lời mời đã tồn tại.")),

				StaffProfileFailure.InvalidRequest =>
					BadRequest(CreateProblem(
						"invalid_staff_request",
						"Thông tin hồ sơ Nhân viên không hợp lệ.")),

				StaffProfileFailure.ConcurrencyConflict =>
					Conflict(CreateProblem(
						"concurrency_conflict",
						"Dữ liệu vừa được thay đổi bởi yêu cầu khác.")),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "staff_creation_failed",
					detail: "Không thể tạo hồ sơ Nhân viên.")
			};
		}
		
		[HttpPost("manager")]
		[Authorize(Policy = AuthPolicies.TenantManagerInvitationCreate)]
		[ProducesResponseType<ManagerProfileResponse>(
	StatusCodes.Status201Created)]
		[ProducesResponseType<ManagerProfileResponse>(
	StatusCodes.Status202Accepted)]
		[ProducesResponseType<ProblemDetails>(
	StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(
	StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(
	StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(
	StatusCodes.Status409Conflict)]
		public async Task<ActionResult<ManagerProfileResponse>> CreateManager(
			[FromBody] CreateManagerProfileRequest request,
			CancellationToken cancellationToken)
		{
			var result =
				await invitationService.CreateManagerAsync(
					request,
					cancellationToken);

			if (result.IsSuccess)
			{
				var statusCode =
					result.Value!.InvitationStatus ==
					InvitationStatusEnum.Sent
						? StatusCodes.Status201Created
						: StatusCodes.Status202Accepted;

				return StatusCode(
					statusCode,
					result.Value);
			}

			return result.Failure switch
			{
				ManagerProfileFailure.InvalidIdentity =>
					Unauthorized(),

				ManagerProfileFailure.ActorNotAllowed =>
					Forbid(),

				ManagerProfileFailure.TenantNotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "tenant_not_found",
						Detail = "Không tìm thấy chung cư."
					}),

				ManagerProfileFailure.TenantUnavailable =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_unavailable",
						Detail = "Chung cư hiện không khả dụng."
					}),

				ManagerProfileFailure.ManagerAlreadyExists =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "manager_already_exists",
						Detail = "Chung cư đã có Quản lý."
					}),

				ManagerProfileFailure.ConcurrencyConflict =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "concurrency_conflict",
						Detail = "Dữ liệu vừa được thay đổi bởi yêu cầu khác."
					}),

				ManagerProfileFailure.ActiveInvitationAlreadyExists =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "manager_invitation_exists",
						Detail = "Đã tồn tại lời mời Quản lý đang hoạt động."
					}),

				ManagerProfileFailure.EmailAlreadyAssigned =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "email_already_assigned",
						Detail = "Email đã được sử dụng."
					}),

				ManagerProfileFailure.PhoneAlreadyAssigned =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "phone_already_assigned",
						Detail = "Số điện thoại đã được sử dụng."
					}),

				ManagerProfileFailure.CitizenIdAlreadyAssigned =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "citizen_id_already_assigned",
						Detail = "CCCD đã được sử dụng trong chung cư."
					}),

				ManagerProfileFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_manager_request",
						Detail = "Thông tin Quản lý không hợp lệ."
					}),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "manager_creation_failed",
					detail: "Không thể tạo hồ sơ Quản lý.")
			};
		}

		[HttpPost("manager/resend-email")]
		[Authorize(Policy = AuthPolicies.TenantManagerInvitationCreate)]
		[ProducesResponseType<ResendManagerInvitationEmailResponse>(
	StatusCodes.Status200OK)]
		[ProducesResponseType<ResendManagerInvitationEmailResponse>(
	StatusCodes.Status202Accepted)]
		[ProducesResponseType<ProblemDetails>(
	StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(
	StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(
	StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(
	StatusCodes.Status409Conflict)]
		public async Task<
	ActionResult<ResendManagerInvitationEmailResponse>>
		ResendManagerEmail( CancellationToken cancellationToken)
		{
			var result =
				await invitationService.ResendManagerInvitationEmailAsync(
					cancellationToken);

			if (result.IsSuccess)
			{
				var statusCode =
					result.Value!.InvitationStatus ==
					InvitationStatusEnum.Sent
						? StatusCodes.Status200OK
						: StatusCodes.Status202Accepted;

				return StatusCode(
					statusCode,
					result.Value);
			}

			return result.Failure switch
			{
				ResendManagerInvitationEmailFailure.InvalidIdentity =>
					Unauthorized(),

				ResendManagerInvitationEmailFailure.ActorNotAllowed =>
					Forbid(),

				ResendManagerInvitationEmailFailure.TenantNotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "tenant_not_found",
						Detail = "Không tìm thấy chung cư."
					}),

				ResendManagerInvitationEmailFailure.ManagerNotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "manager_not_found",
						Detail = "Chưa có hồ sơ Quản lý."
					}),

				ResendManagerInvitationEmailFailure.TenantUnavailable =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_unavailable",
						Detail = "Chung cư hiện không khả dụng."
					}),

				ResendManagerInvitationEmailFailure.ManagerNotWorking =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "manager_not_working",
						Detail = "Quản lý hiện không ở trạng thái đang làm việc."
					}),

				ResendManagerInvitationEmailFailure.ManagerAlreadyActivated =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "manager_already_activated",
						Detail = "Quản lý đã đổi mật khẩu, không thể gửi lại mật khẩu tạm."
					}),

				ResendManagerInvitationEmailFailure.InvitationNotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "manager_invitation_not_found",
						Detail = "Không tìm thấy bản ghi email tham gia hệ thống."
					}),

				ResendManagerInvitationEmailFailure.ConcurrencyConflict =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "concurrency_conflict",
						Detail = "Dữ liệu vừa được thay đổi bởi yêu cầu khác."
					}),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "manager_email_failed",
					detail: "Không thể gửi lại email Quản lý.")
			};
		}

		[HttpPost("staff/{staffId:guid}/resend-email")]
		[Authorize(Policy = AuthPolicies.TenantStaffInvitationCreate)]
		[ProducesResponseType<ResendStaffInvitationEmailResponse>(
			StatusCodes.Status200OK)]
		[ProducesResponseType<ResendStaffInvitationEmailResponse>(
			StatusCodes.Status202Accepted)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<
		ActionResult<ResendStaffInvitationEmailResponse>> ResendStaffEmail(
			[FromRoute] Guid staffId,
			CancellationToken cancellationToken)
		{
			var result =
				await invitationService.ResendStaffInvitationEmailAsync(
					staffId,
					cancellationToken);

			if (result.IsSuccess)
			{
				var statusCode =
					result.Value!.InvitationStatus ==
					InvitationStatusEnum.Sent
						? StatusCodes.Status200OK
						: StatusCodes.Status202Accepted;

				return StatusCode(
					statusCode,
					result.Value);
			}

			return result.Failure switch
			{
				ResendStaffInvitationEmailFailure.InvalidIdentity =>
					Unauthorized(),

				ResendStaffInvitationEmailFailure.ActorNotAllowed =>
					Forbid(),

				ResendStaffInvitationEmailFailure.TenantNotFound =>
					NotFound(CreateProblem(
						"tenant_not_found",
						"Không tìm thấy chung cư.")),

				ResendStaffInvitationEmailFailure.StaffNotFound =>
					NotFound(CreateProblem(
						"staff_not_found",
						"Không tìm thấy hồ sơ Nhân viên.")),

				ResendStaffInvitationEmailFailure.InvitationNotFound =>
					NotFound(CreateProblem(
						"staff_invitation_not_found",
						"Không tìm thấy lời mời Nhân viên.")),

				ResendStaffInvitationEmailFailure.TenantUnavailable =>
					Conflict(CreateProblem(
						"tenant_unavailable",
						"Chung cư hiện không khả dụng.")),

				ResendStaffInvitationEmailFailure.StaffNotWorking =>
					Conflict(CreateProblem(
						"staff_not_working",
						"Nhân viên không ở trạng thái đang làm việc.")),

				ResendStaffInvitationEmailFailure.StaffAlreadyActivated =>
					Conflict(CreateProblem(
						"staff_already_activated",
						"Nhân viên đã đổi mật khẩu, không thể gửi lại mật khẩu tạm.")),

				ResendStaffInvitationEmailFailure.ConcurrencyConflict =>
					Conflict(CreateProblem(
						"concurrency_conflict",
						"Dữ liệu vừa được thay đổi bởi yêu cầu khác.")),

				ResendStaffInvitationEmailFailure.PasswordResetFailed =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "password_reset_failed",
						detail: "Không thể tạo mật khẩu tạm mới."),

				_ =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "staff_email_failed",
						detail: "Không thể gửi lại email Nhân viên.")
			};
		}

		private static ProblemDetails CreateProblem(
			string title,
			string detail,
			int statusCode = StatusCodes.Status409Conflict)
		{
			return new ProblemDetails
			{
				Status = statusCode,
				Title = title,
				Detail = detail
			};
		}
	}
}
