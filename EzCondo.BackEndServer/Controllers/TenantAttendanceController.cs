using EzCondo.BackEndServer.Contracts.Attendance;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.Attendance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers;

[ApiController]
[Route("api/tenant/attendance")]
public sealed class TenantAttendanceController(
	IAttendanceService attendanceService)
	: ControllerBase
{
	[HttpPost("qr-sessions")]
	[Authorize(Policy = AuthPolicies.TenantAttendanceQrCreate)]
	[ProducesResponseType<AttendanceQrSessionResponse>(StatusCodes.Status201Created)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
	public async Task<ActionResult<AttendanceQrSessionResponse>> CreateQrSession(
		CancellationToken cancellationToken)
	{
		var result = await attendanceService.CreateQrSessionAsync(cancellationToken);

		if (result.IsSuccess)
		{
			return StatusCode(StatusCodes.Status201Created, result.Value);
		}

		return result.Failure switch
		{
			CreateAttendanceQrSessionFailure.InvalidIdentity => Unauthorized(),
			CreateAttendanceQrSessionFailure.QrGenerationForbidden => Forbid(),
			CreateAttendanceQrSessionFailure.TenantNotOperational =>
				Conflict(new ProblemDetails
				{
					Status = StatusCodes.Status409Conflict,
					Title = "tenant_not_operational",
					Detail = "Chung cư hiện không hoạt động."
				}),
			_ => Problem(
				statusCode: StatusCodes.Status500InternalServerError,
				title: "attendance_qr_generation_failed",
				detail: "Không thể tạo mã QR chấm công.")
		};
	}

	[HttpPost("check-ins")]
	[Authorize(Policy = AuthPolicies.TenantAttendanceCheckIn)]
	[ProducesResponseType<CheckInAttendanceResponse>(StatusCodes.Status201Created)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
	public async Task<ActionResult<CheckInAttendanceResponse>> CheckIn(
		[FromBody] CheckInAttendanceRequest request,
		CancellationToken cancellationToken)
	{
		var result = await attendanceService.CheckInAsync(
			request,
			cancellationToken);

		if (result.IsSuccess)
		{
			return StatusCode(StatusCodes.Status201Created, result.Value);
		}

		return result.Failure switch
		{
			CheckInAttendanceFailure.InvalidRequest =>
				BadRequest(new ProblemDetails
				{
					Status = StatusCodes.Status400BadRequest,
					Title = "invalid_attendance_qr_request",
					Detail = "Payload QR hoặc mã idempotency không hợp lệ."
				}),
			CheckInAttendanceFailure.InvalidIdentity => Unauthorized(),
			CheckInAttendanceFailure.CheckInForbidden => Forbid(),
			CheckInAttendanceFailure.StaffNotWorking =>
				Conflict(new ProblemDetails
				{
					Status = StatusCodes.Status409Conflict,
					Title = "staff_not_working",
					Detail = "Nhân viên không ở trạng thái đang làm việc."
				}),
			CheckInAttendanceFailure.TenantNotOperational =>
				Conflict(new ProblemDetails
				{
					Status = StatusCodes.Status409Conflict,
					Title = "tenant_not_operational",
					Detail = "Chung cư hiện không hoạt động."
				}),
			CheckInAttendanceFailure.QrNotFound =>
				NotFound(new ProblemDetails
				{
					Status = StatusCodes.Status404NotFound,
					Title = "attendance_qr_not_found",
					Detail = "Mã QR không tồn tại hoặc không thuộc chung cư hiện tại."
				}),
			CheckInAttendanceFailure.QrExpired =>
				Conflict(new ProblemDetails
				{
					Status = StatusCodes.Status409Conflict,
					Title = "attendance_qr_expired",
					Detail = "Mã QR đã hết hạn 30 giây. Vui lòng quét mã mới."
				}),
			CheckInAttendanceFailure.AlreadyCheckedIn =>
				Conflict(new ProblemDetails
				{
					Status = StatusCodes.Status409Conflict,
					Title = "attendance_already_checked_in",
					Detail = "Nhân viên đã chấm công trong ngày hôm nay."
				}),
			_ => Problem(
				statusCode: StatusCodes.Status500InternalServerError,
				title: "attendance_check_in_failed",
				detail: "Không thể ghi nhận chấm công.")
		};
	}
}
