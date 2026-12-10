using EzCondo.BackEndServer.Contracts.PlatformDashboard;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.PlatformDashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.PlatformDashboardRead)]
[Route("api/platform/dashboard")]
public sealed class PlatformDashboardController(
	IPlatformDashboardService dashboardService)
	: ControllerBase
{
	[HttpGet]
	[ProducesResponseType<PlatformDashboardResponse>(
		StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status401Unauthorized)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status403Forbidden)]
	public async Task<ActionResult<PlatformDashboardResponse>> Get(
		CancellationToken cancellationToken)
	{
		var result = await dashboardService.GetAsync(
			cancellationToken);

		if (result.IsSuccess)
		{
			return Ok(result.Value);
		}

		return result.Failure switch
		{
			GetPlatformDashboardFailure.SnapshotInvalid =>
				Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "platform_dashboard_snapshot_invalid",
					detail: "Snapshot Dashboard không hợp lệ."),

			_ => Problem(
				statusCode: StatusCodes.Status500InternalServerError,
				title: "get_platform_dashboard_failed",
				detail: "Không thể tải thống kê nền tảng.")
		};
	}

}
