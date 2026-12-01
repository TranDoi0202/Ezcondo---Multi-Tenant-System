using EzCondo.BackEndServer.Contracts.AccountInvitations;
using EzCondo.BackEndServer.Contracts.Residents;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.AccountInvitations;
using EzCondo.BackEndServer.Services.Residents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	public sealed class TenantResidentsController(
		IAccountInvitationWorkflowService invitationService,
		IResidentListService residentListService,
		IResidentQueryService residentQueryService)
		: ControllerBase
	{
		[HttpPost]
		[Authorize(Policy = AuthPolicies.TenantResidentCreateAndInvite)]
		[Route("api/tenant/apartments/{apartmentId:guid}/residents")]
		[ProducesResponseType<AccountInvitationResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType<AccountInvitationResponse>(StatusCodes.Status202Accepted)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<AccountInvitationResponse>> Create(
			Guid apartmentId,
			[FromBody] CreateAccountInvitationRequest request,
			CancellationToken cancellationToken)
		{
			request.ApartmentId = apartmentId;

			var result = await invitationService.CreateAsync(
				AccountInvitationOperation.StaffToResident,
				null,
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

				CreateAccountInvitationFailure.ApartmentNotFound or
				CreateAccountInvitationFailure.ContractNotFound =>
					NotFound(),

				CreateAccountInvitationFailure.TenantUnavailable or
				CreateAccountInvitationFailure.ApartmentAlreadyHasResident or
				CreateAccountInvitationFailure.ApartmentNotOccupied or
				CreateAccountInvitationFailure.ContractApartmentMismatch or
				CreateAccountInvitationFailure.ContractNotActive or
				CreateAccountInvitationFailure.ActiveInvitationAlreadyExists or
				CreateAccountInvitationFailure.EmailAlreadyAssigned or
				CreateAccountInvitationFailure.PhoneAlreadyAssigned or
				CreateAccountInvitationFailure.ContractAlreadyAssigned =>
					Conflict(),

				CreateAccountInvitationFailure.TargetRoleNotFound =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "target_user_not_found",
						detail: "Quyền Nhân viên chưa được cấu hình cho Chung cư."),

				CreateAccountInvitationFailure.ActorNotAllowed =>
					Forbid(),

				CreateAccountInvitationFailure.ResidentBindingRequired or
				CreateAccountInvitationFailure.InvalidOperation =>
					BadRequest(),

				CreateAccountInvitationFailure.CitizenIdAlreadyAssigned or
				CreateAccountInvitationFailure.ConcurrencyConflict =>
					Conflict(),

				_ =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "resident_creation_failed",
						detail: "Không thể tạo hồ sơ cư dân.")
			};
		}

		[HttpGet]
		[Authorize(Policy = AuthPolicies.TenantResidentRead)]
		[Route("api/tenant/residents")]
		[ProducesResponseType<ResidentListResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<ResidentListResponse>> GetListAsync(
			[FromQuery] GetResidentListRequest request,
			CancellationToken cancellationToken)
		{
			var result = await residentListService.GetListAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				GetResidentListFailure.InvalidIdentity =>
					Unauthorized(),
				
				GetResidentListFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không được phép xem danh sách cư dân."
					}),

				_=> Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "resident_list_failed",
						detail: "Không thể lấy danh sách cư dân.")
			};
		}

		[HttpGet("api/tenant/residents/search")]
		[Authorize(Policy = AuthPolicies.TenantResidentRead)]
		[ProducesResponseType<ResidentSearchResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<ResidentSearchResponse>> Search(
			[FromQuery] SearchResidentsRequest request,
			CancellationToken cancellationToken)
		{
			var result = await residentQueryService.SearchAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				ResidentQueryFailure.InvalidIdentity =>
					Unauthorized(),

				ResidentQueryFailure.TenantNotOperational =>
					Conflict(),

				ResidentQueryFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_search_request",
						Detail = "Thông tin phân trang hoặc nội dung tìm kiếm không hợp lệ."
					}),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "resident_search_failed",
					detail: "Không thể tìm kiếm cư dân.")
			};
		}

		[HttpGet("api/tenant/residents/{residentId:guid}")]
		[Authorize(Policy = AuthPolicies.TenantResidentRead)]
		[ProducesResponseType<ResidentDetailResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<ResidentDetailResponse>> GetDetail(
			Guid residentId,
			CancellationToken cancellationToken)
		{
			var result = await residentQueryService.GetDetailAsync(
				residentId,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				ResidentQueryFailure.InvalidIdentity =>
					Unauthorized(),

				ResidentQueryFailure.TenantNotOperational =>
					Conflict(),

				ResidentQueryFailure.ResidentNotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "resident_not_found",
						Detail = "Không tìm thấy chi tiết cư dân."
					}),

				_=> Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "resident_detail_failed",
					detail: "Không thể lấy chi tiết cư dân.")
			};
		}
	}
}
