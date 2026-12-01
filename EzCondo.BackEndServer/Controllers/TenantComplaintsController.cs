using EzCondo.BackEndServer.Contracts.Complaints;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.Complaints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	public sealed class TenantComplaintsController(
		IComplaintListService complaintListService,
		IComplaintStatusService complaintStatusService)
		: ControllerBase
	{
		[HttpGet("api/tenant/complaints")]
		[Authorize(Policy = AuthPolicies.TenantComplaintRead)]
		[ProducesResponseType<ComplaintListResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<ComplaintListResponse>> GetList(
			[FromQuery] GetComplaintListRequest request,
			CancellationToken cancellationToken)
		{
			var result = await complaintListService.GetListAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				ComplaintListFailure.InvalidRequest =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_complaint_list_request",
						Detail = "Thông tin phân trang hoặc trạng thái lọc không hợp lệ."
					}),

				ComplaintListFailure.InvalidIdentity =>
					Unauthorized(),

				ComplaintListFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Tenant hiện không dược phép xem khiếu nại."
					}),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "complaint_list_failed",
					detail: "Không thể lấy danh sách khiếu nại.")
			};
		}

		[HttpPatch("api/tenant/complaints/{complaintId:guid}/acknowledge")]
		[Authorize(Policy=AuthPolicies.TenantComplaintUpdate)]
		public Task<ActionResult<ComplaintStatusUpdateResponse>> Acknowledge(
			Guid complaintId,
			CancellationToken cancellationToken)
		{
			return UpdateStatus(
				complaintId,
				ComplaintStatusEnum.Acknowledged,
				cancellationToken);
		}

		[HttpPatch("api/tenant/complaints/{complaintId:guid}/reject")]
		[Authorize(Policy = AuthPolicies.TenantComplaintUpdate)]
		public Task<ActionResult<ComplaintStatusUpdateResponse>> Reject(
			Guid complaintId,
			CancellationToken cancellationToken)
		{
			return UpdateStatus(
				complaintId,
				ComplaintStatusEnum.Rejected,
				cancellationToken);
		}
		
		
		[HttpPatch("api/tenant/complaints/{complaintId:guid}/resolve")]
		[Authorize(Policy = AuthPolicies.TenantComplaintResolve)]
		public Task<ActionResult<ComplaintStatusUpdateResponse>> Resolve(
			Guid complaintId,
			CancellationToken cancellationToken)
		{
			return UpdateStatus(
				complaintId,
				ComplaintStatusEnum.Resolved,
				cancellationToken);
		}

		private async Task<ActionResult<ComplaintStatusUpdateResponse>> UpdateStatus(
			Guid complaintId,
			ComplaintStatusEnum targetStatus,
			CancellationToken cancellationToken)
		{
			var result = await complaintStatusService.UpdateStatusAsync(
				complaintId,
				targetStatus,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				ComplaintStatusUpdateFailure.InvalidIdentity =>
					Unauthorized(),

				ComplaintStatusUpdateFailure.ComplaintNotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "complaint_not_found",
						Detail = "Không tìm thấy khiếu nại."
					}),

				ComplaintStatusUpdateFailure.InvalidTransition =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "invalid_complaint_transition",
						Detail = "Trạng thái hiện tại không cho phép chuyển đổi."
					}),

				ComplaintStatusUpdateFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				ComplaintStatusUpdateFailure.ResidentNotFound =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "resident_not_found",
						Detail = "Không tìm thấy cư dân tạo khiếu nại."
					}),

				ComplaintStatusUpdateFailure.ConcurrencyConflict =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "complaint_concurrency_conflic",
						Detail = "Khiếu nại vừa được người khác cập nhật."
					}),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "complaint_status_update_failed",
					detail: "Không thể cập nhật trạng tháu khiếu nại.")
			};
		}
	}
}
