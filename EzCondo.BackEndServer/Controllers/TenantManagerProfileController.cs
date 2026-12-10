using EzCondo.BackEndServer.Contracts.Managers;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.Managers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Route("api/tenant/manager")]
	[Authorize(Policy = AuthPolicies.TenantScope)]
	public sealed class TenantManagerProfileController(
		IManagerProfileQueryService managerProfileQueryService)
		: ControllerBase
	{
		[HttpGet("profile")]
		[Authorize(Policy = AuthPolicies.TenantManagerProfileRead)]
		[ProducesResponseType<ManagerProfileDetailResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
		public async Task<ActionResult<ManagerProfileDetailResponse>> GetProfile(
			CancellationToken cancellationToken)
		{
			var result = await managerProfileQueryService.GetAsync(
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				ManagerProfileReadFailure.InvalidIdentity =>
					Unauthorized(),

				ManagerProfileReadFailure.ActorNotAllowed =>
					Forbid(),

				ManagerProfileReadFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				ManagerProfileReadFailure.ManagerNotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "manager_not_found",
						Detail = "Chung cư chưa có quản lý."
					}),

				ManagerProfileReadFailure.DataInconsistent =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "manager_data_inconsistent",
						Detail = "Dữ liệu quản lý của chung cư không nhất quán."
					}),

				ManagerProfileReadFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "manager_profile_read_failed",
						detail: "Không thể đọc thông tin quản lý."),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "manager_profile_read_failed",
					detail: "Không thể đọc thông tin quản lý.")
			};
		}
	}
}
