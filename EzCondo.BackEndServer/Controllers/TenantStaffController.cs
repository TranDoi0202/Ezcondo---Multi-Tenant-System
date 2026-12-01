using EzCondo.BackEndServer.Contracts.Staffs;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.Staff;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Route("api/tenant/staff")]
	[Authorize(Policy = AuthPolicies.TenantStaffRead)]
	public sealed class TenantStaffController(
		IStaffQueryService staffQueryService,
		IStaffStatusService staffStatusService,
		IStaffDetailService staffDetailService,
		IStaffListService staffListService)
		: ControllerBase
	{
		[HttpGet("search")]
		[ProducesResponseType<StaffSearchResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<StaffSearchResponse>> Search(
			[FromQuery] SearchStaffRequest request,
			CancellationToken cancellationToken)
		{
			var result = await staffQueryService.SearchAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				StaffSearchFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_staff_search_request",
						Detail = "Từ khóa hoặc thông tin phân trang không hợp lệ."
					}),

				StaffSearchFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				StaffSearchFailure.InvalidIdentity =>
					Unauthorized(),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "staff_search_failed",
					detail: "Không thể tìm kiếm thông tin nhân viên.")
			};
		}

		[HttpPatch("{staffId:guid}/status")]
		[Authorize(Policy = AuthPolicies.TenantStaffUpdate)]
		[ProducesResponseType<UpdateStaffStatusResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<UpdateStaffStatusResponse>> UpdateStatus(
			Guid staffId,
			[FromBody] UpdateStaffStatusRequest request,
			CancellationToken cancellationToken)
		{
			var result = await staffStatusService.UpdateStatusAsync(
				staffId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				StaffStatusUpdateFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_staff_status_request",
						Detail = "Trạng thái của nhân viên không hợp lệ."
					}),

				StaffStatusUpdateFailure.InvalidIdentity =>
					Unauthorized(),

				StaffStatusUpdateFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không còn hoạt động."
					}),

				StaffStatusUpdateFailure.StaffNotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "staff_not_found",
						Detail = "Không tìm thấy nhân viên trong chung cư."
					}),

				StaffStatusUpdateFailure.StaffAccountInviting =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "staff_account_inviting",
						Detail = "Tài khoản đang chờ kích hoạt."
					}),

				StaffStatusUpdateFailure.StaffAccountLocked =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "staff_account_locked",
						Detail = "Tài khoản đnag bị khóa và không thể " +
							"cập nhật trạng thái làm việc."
					}),

				StaffStatusUpdateFailure.ConcurrencyConflict =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "staff_status_concurrency_conflict",
						Detail = "Dữ liệu nhân viên vừa được cập nhật bởi người khác."
					}),

				StaffStatusUpdateFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "staff_status_update_failed",
						detail: "Không thể cập nhật trạng thái nhân viên."),

				_ => Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "staff_status_update_failed",
						detail: "Không thể cập nhật trạng thái nhân viên.")
			};
		}

		[HttpGet("{staffId:guid}")]
		[Authorize(Policy = AuthPolicies.TenantStaffDetailRead)]
		[ProducesResponseType<StaffDetailResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<StaffDetailResponse>> GetDetail(
			Guid staffId,
			[FromQuery] GetStaffDetailRequest request,
			CancellationToken cancellationToken)
		{
			var result = await staffDetailService.GetDetailAsync(
				staffId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				StaffDetailFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_staff_detail_request",
						Detail = "Tham số nhân viên hoặc phân trang trong " +
							"bảng lương không hợp lệ."
					}),

				StaffDetailFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				StaffDetailFailure.StaffNotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "staff_not_found",
						Detail = "Không tìm thấy thông tin nhân viên."
					}),

				StaffDetailFailure.InvalidIdentity =>
					Unauthorized(),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "staff_detail_failed",
					detail: "Không thể lấy chi tiết nhân viên.")
			};
		}

		[HttpGet]
		[ProducesResponseType<StaffListResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<StaffListResponse>> GetList(
			[FromQuery] GetStaffListRequest request,
			CancellationToken cancellationToken)
		{
			var result = await staffListService.GetListAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				StaffListFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_staff_list_request",
						Detail = "Thông tin phân trang không hợp lệ."
					}),

				StaffListFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				StaffListFailure.InvalidIdentity =>
					Unauthorized(),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "staff_list_failed",
					detail: "Không thể lấy danh sách nhân viên.")
			};
		}
	}
}
