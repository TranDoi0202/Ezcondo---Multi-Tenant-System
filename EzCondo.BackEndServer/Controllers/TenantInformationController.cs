using EzCondo.BackEndServer.Contracts.TenantInformation;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.TenantInformation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers;

[ApiController]
[Route("api/tenant/tenant-information")]
[Authorize(Policy = AuthPolicies.TenantInformationRead)]
public sealed class TenantInformationController(
	ITenantInformationService tenantInformationService)
	: ControllerBase
{
	[HttpGet]
	[ProducesResponseType<TenantInformationResponse>(
		StatusCodes.Status200OK)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status401Unauthorized)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status403Forbidden)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status404NotFound)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status409Conflict)]
	[ProducesResponseType<ProblemDetails>(
	StatusCodes.Status500InternalServerError)]
	public async Task<ActionResult<TenantInformationResponse>> Get(
		CancellationToken cancellationToken)
	{
		var result = await tenantInformationService.GetAsync(
			cancellationToken);

		if (result.IsSuccess)
		{
			return Ok(result.Value);
		}

		return result.Failure switch
		{
			TenantInformationFailure.InvalidIdentity =>
				Unauthorized(),

			TenantInformationFailure.InvalidTenantRole =>
				Forbid(),

			TenantInformationFailure.UserNotFound =>
				NotFound(new ProblemDetails
				{
					Status = StatusCodes.Status404NotFound,
					Title = "tenant_user_not_found",
					Detail = "Không tìm thấy tài khoản tenant đang hoạt động."
				}),

			TenantInformationFailure.TenantNotFound =>
				NotFound(new ProblemDetails
				{
					Status = StatusCodes.Status404NotFound,
					Title = "tenant_not_found",
					Detail = "Không tìm thấy thông tin chung cư."
				}),

			TenantInformationFailure.TenantNotOperational =>
				Conflict(new ProblemDetails
				{
					Status = StatusCodes.Status409Conflict,
					Title = "tenant_not_operational",
					Detail = "Chung cư hiện không hoạt động."
				}),

			TenantInformationFailure.PersistenceFailure =>
				Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "tenant_information_failed",
					detail: "Không thể đọc thông tin chung cư."),

			_ =>
				Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "tenant_information_failed",
					detail: "Không thể đọc thông tin chung cư.")
		};
	}
}