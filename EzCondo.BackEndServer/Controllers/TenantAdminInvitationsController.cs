using EzCondo.BackEndServer.Contracts.AccountInvitations;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Authorize(Policy = AuthPolicies.PlatformTenantInvitationCreate)]
	[Route("api/platform/tenants/{tenantId:guid}/tenant-admin")]
	public sealed class TenantAdminInvitationsController(
		IAccountInvitationWorkflowService invitationService)
		: ControllerBase
	{
		[HttpPost]
		[ProducesResponseType<AccountInvitationResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType<AccountInvitationResponse>(StatusCodes.Status202Accepted)]
		[ProducesResponseType(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
		public async Task<ActionResult<AccountInvitationResponse>> 
			CreateTenantAdmin(
				[FromRoute] Guid tenantId,
				[FromBody] CreateTenantAdminRequest request,
				CancellationToken cancellationToken)
		{
			if(request is null)
			{
				return BadRequest(CreateProblem(
					StatusCodes.Status400BadRequest,
					"invalid_request",
					"Dữ liệu lời mời không được để trống."));
			}

			var result = await invitationService.CreateTenantAdminAsync(
				tenantId,
				request,
				cancellationToken);

			if (result.IsSuccess && result.Value is not null)
			{
				var statusCode = result.Value.Status == InvitationStatusEnum.Sent
					? StatusCodes.Status201Created
					: StatusCodes.Status202Accepted;

				return StatusCode(
					statusCode,
					result.Value);
			}

			return result.Failure switch
			{
				CreateAccountInvitationFailure.TenantNotFound =>//
					NotFound(CreateProblem(
						StatusCodes.Status404NotFound,
						"tenant_not_found",
						"Không tìm thấy chung cư.")),
				
				CreateAccountInvitationFailure.InvalidIdentity =>//
					Unauthorized(CreateProblem(
						StatusCodes.Status401Unauthorized,
						"invalid_identity",
						"Không xác định được tài khoản hiện tại.")),
				
				CreateAccountInvitationFailure.InvalidOperation =>//
					BadRequest(CreateProblem(
						StatusCodes.Status400BadRequest,
						"invalid_invitation_request",
						"Dữ liệu lời mời không hợp lệ.")),

				CreateAccountInvitationFailure.TenantUnavailable =>//
					Conflict(CreateProblem(
						StatusCodes.Status409Conflict,
						"tenant_unavailable",
						"Tenant hiện không hoạt động hoặc thời gian " +
							"dùng thử đã hết.")),


				CreateAccountInvitationFailure.ActorNotAllowed =>//
					Forbid(),

				CreateAccountInvitationFailure.ConcurrencyConflict =>//
					Conflict(CreateProblem(
						StatusCodes.Status409Conflict,
						"account_conflict",
						"Dữ liệu vừa được thay đổi bởi một yêu cầu khác.")),

				CreateAccountInvitationFailure.TargetUserAlreadyActive =>
					Conflict(CreateProblem(
					StatusCodes.Status409Conflict,
					"tenant_admin_already_exists",
					"Tenant đã có Chủ chung cư đang hoạt động.")),

				CreateAccountInvitationFailure.ActiveInvitationAlreadyExists =>
					Conflict(CreateProblem(
						StatusCodes.Status409Conflict,
						"tenant_admin_invitation_already_exists",
						"Tenant đã có lời mời Chủ chung cư đang chờ xử lý.")),
				
				CreateAccountInvitationFailure.EmailAlreadyAssigned or
				CreateAccountInvitationFailure.PhoneAlreadyAssigned or
				CreateAccountInvitationFailure.CitizenIdAlreadyAssigned =>
					Conflict(CreateProblem(
						StatusCodes.Status409Conflict,
						"account_conflict",
						"Email, số điện thoại, CCCD hoặc lời mời đang bị trùng.")),

				CreateAccountInvitationFailure.TargetRoleNotFound =>//
					Problem(
						statusCode:
							StatusCodes.Status500InternalServerError,
						title:
							"target_role_not_found",
						detail:
							"Tenant chưa được cấu hình role TENANT_ADMIN."),

				_=> Problem(
					statusCode:
						StatusCodes.Status500InternalServerError,
					title:
						"tenant_admin_invitation_failed",
					detail:
						"Không thể tạo lời mời Chủ chung cư.")
			};
		}

		private static ProblemDetails CreateProblem(
			int status, 
			string code, 
			string detail)
		{
			return new ProblemDetails
			{
				Status = status,
				Title = code,
				Detail = detail
			};
		}
	}
}
