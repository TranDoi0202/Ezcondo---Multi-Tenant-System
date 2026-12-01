using EzCondo.BackEndServer.Contracts.AccountInvitations;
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
		[HttpPost("manager")]
		[Authorize(Policy = AuthPolicies.TenantManagerInvitationCreate)]
		[ProducesResponseType<AccountInvitationResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType<AccountInvitationResponse>(StatusCodes.Status202Accepted)]
		public Task<ActionResult<AccountInvitationResponse>> CreateManager(
			[FromBody] CreateAccountInvitationRequest request,
			CancellationToken cancellationToken)
		{
			return CreateInternal(
				AccountInvitationOperation.TenantAdminToManager,
				request,
				cancellationToken);
		}

		[HttpPost("staff")]
		[Authorize(Policy = AuthPolicies.TenantStaffInvitationCreate)]
		[ProducesResponseType<AccountInvitationResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType<AccountInvitationResponse>(StatusCodes.Status202Accepted)]

		public Task<ActionResult<AccountInvitationResponse>> CreateStaff(
			[FromBody] CreateAccountInvitationRequest request,
			CancellationToken cancellationToken)
		{
			return CreateInternal(
				AccountInvitationOperation.ManagerToStaff,
				request,
				cancellationToken);
		}

		private async Task<ActionResult<AccountInvitationResponse>> CreateInternal(
			AccountInvitationOperation operation,
			CreateAccountInvitationRequest request,
			CancellationToken cancellationToken)
		{
			var result = await invitationService.CreateAsync(
				operation,
				routeTenantId: null,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				var statusCode =
					result.Value!.Status == InvitationStatusEnum.Sent
						? StatusCodes.Status201Created
						: StatusCodes.Status202Accepted;

				return StatusCode(statusCode, result.Value);
			}

			return result.Failure switch
			{
				CreateAccountInvitationFailure.InvalidIdentity =>
					Unauthorized(),

				CreateAccountInvitationFailure.ActorNotAllowed =>
					Forbid(),

				CreateAccountInvitationFailure.TenantNotFound =>
					NotFound(CreateProblem(
						"tenant_not_found",
						"Không tìm thấy chung cư.")),

				CreateAccountInvitationFailure.TenantUnavailable =>
					Conflict(CreateProblem(
						"tenant_unavailable",
						"Chung cư hiện không khả dụng.")),

				CreateAccountInvitationFailure.TargetRoleNotFound =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "target_role_not_found",
						detail: "Role đích chưa được cấu hình."),

				CreateAccountInvitationFailure.TargetUserAlreadyActive or
				CreateAccountInvitationFailure.ActiveInvitationAlreadyExists or
				CreateAccountInvitationFailure.EmailAlreadyAssigned or
				CreateAccountInvitationFailure.PhoneAlreadyAssigned or
				CreateAccountInvitationFailure.CitizenIdAlreadyAssigned =>
					Conflict(CreateProblem(
						"account_conflict",
						"Thông tin tài khoản đã tồn tại hoặc đang có lời mời hoạt động.")),

				CreateAccountInvitationFailure.InvalidOperation =>
					BadRequest(CreateProblem(
						"invalid_invitation_operation",
						"Dữ liệu không phù hợp với loại lời mời.")),

				CreateAccountInvitationFailure.ConcurrencyConflict =>
					Conflict(CreateProblem(
						"concurrency_conflict",
						"Dữ liệu vừa được thay đổi bởi môt yêu cầu khác.")),

				_ => Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "account_invitation_failed",
						detail: "Không thể tạo lời mời.")
			};
		}

		private static ProblemDetails CreateProblem(
			string title, 
			string detail)
		{
			return new ProblemDetails
			{
				Status = StatusCodes.Status409Conflict,
				Title = title,
				Detail = detail
			};
		}
	}
}
