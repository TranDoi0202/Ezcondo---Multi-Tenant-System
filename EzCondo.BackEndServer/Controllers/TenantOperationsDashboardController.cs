using EzCondo.BackEndServer.Contracts.TenantOperationsDashboard;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.TenantOperationsDashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers;

[ApiController]
[Route("api/tenant/operations-dashboard")]
[Authorize(Policy = AuthPolicies.TenantScope)]
public sealed class TenantOperationsDashboardController(
	ITenantOperationsDashboardService service)
	: ControllerBase
{
	[HttpGet]
	[Authorize(Policy =
		AuthPolicies.TenantOperationsDashboardRead)]
	[ProducesResponseType<TenantOperationsDashboardResponse>(
		StatusCodes.Status200OK)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status401Unauthorized)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status403Forbidden)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status409Conflict)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status500InternalServerError)]
	public async Task<ActionResult<TenantOperationsDashboardResponse>> Get(
		CancellationToken cancellationToken)
	{
		var result = await service.GetAsync(
			cancellationToken);

		if (result.IsSuccess)
		{
			return Ok(result.Value);
		}

		return result.Failure switch
		{
			GetTenantOperationsDashboardFailure.InvalidIdentity =>
				Unauthorized(new ProblemDetails
				{
					Status = StatusCodes.Status401Unauthorized,
					Title = "invalid_tenant_identity",
					Detail = "JWT Tenant không hợp lệ."
				}),

			GetTenantOperationsDashboardFailure.TenantNotOperational =>
				Conflict(new ProblemDetails
				{
					Status = StatusCodes.Status409Conflict,
					Title = "tenant_not_operational",
					Detail = "Chung cư hiện không hoạt động."
				}),

			GetTenantOperationsDashboardFailure.SnapshotInvalid =>
				Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "dashboard_snapshot_invalid",
					detail: "Snapshot Dashboard không hợp lệ."),

			GetTenantOperationsDashboardFailure.PersistenceFailure =>
				Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "dashboard_load_failed",
					detail: "Không thể tải Dashboard vận hành."),

			_ => Problem(
				statusCode: StatusCodes.Status500InternalServerError,
				title: "dashboard_load_failed")
		};
	}
}
