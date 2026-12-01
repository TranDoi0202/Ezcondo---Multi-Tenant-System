using EzCondo.BackEndServer.Contracts.TenantProfiles;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.TenantProfiles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Route("api/tenant/profile")]
	[Authorize(Policy = AuthPolicies.TenantScope)]
	public sealed class TenantProfileController(
		ITenantProfileService tenantProfileService)
		: ControllerBase
	{
		[HttpGet]
		[ProducesResponseType<TenantProfileResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<TenantProfileResponse>> Get(
			CancellationToken cancellationToken)
		{
			var result = await tenantProfileService.GetAsync(
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				TenantProfileFailure.InvalidIdentity =>
					Unauthorized(),

				TenantProfileFailure.InvalidTenantRole =>
					Forbid(),

				TenantProfileFailure.UserNotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "tenant_profile_not_found",
						Detail = "Không tìm thấy hồ sơ cá nhân."
					}),

				TenantProfileFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				TenantProfileFailure.PersistenceFailure =>
					Problem
					(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "tenant_profile_failed",
						detail: "Không thể đọc hồ sơ cá nhân."
					),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "tenant_profile_failed",
					detail: "Không thể đọc hồ sơ cá nhân.")
			};
		}
	}
}
