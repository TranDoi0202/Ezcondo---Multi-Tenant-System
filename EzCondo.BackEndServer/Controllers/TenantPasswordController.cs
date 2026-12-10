using EzCondo.BackEndServer.Contracts.Authentication.Tenant;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/tenant/auth")]
public sealed class TenantPasswordController(
	ITenantPasswordChangeService passwordChangeService)
	: ControllerBase
{
	[HttpPost("change-password")]
	[Authorize(Policy = AuthPolicies.TenantScope)]
	[ProducesResponseType<ChangeTenantPasswordResponse>(
		StatusCodes.Status200OK)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status400BadRequest)]
	public async Task<ActionResult<ChangeTenantPasswordResponse>>
		ChangePassword(
			[FromBody] ChangeTenantPasswordRequest request,
			CancellationToken cancellationToken)
	{
		var response =
			await passwordChangeService.ChangeAsync(
				request,
				cancellationToken);

		if (response is null)
		{
			return BadRequest(new ProblemDetails
			{
				Status = StatusCodes.Status400BadRequest,
				Title = "password_change_failed",
				Detail = "Mật khẩu hiện tại hoặc mật khẩu mới không hợp lệ."
			});
		}

		return Ok(response);
	}

	[AllowAnonymous]
	[HttpPost("first-login/change-password")]
	[ProducesResponseType<TenantAccessTokenResponse>(StatusCodes.Status200OK)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
	public async Task<ActionResult<TenantAccessTokenResponse>>
		ChangeFirstLoginPassword(
			[FromBody] FirstLoginChangePasswordRequest request,
			CancellationToken cancellationToken)
	{
		var authorization = Request.Headers.Authorization.ToString();
		const string bearerPrefix = "Bearer ";
		if (!authorization.StartsWith(
				bearerPrefix,
				StringComparison.OrdinalIgnoreCase))
		{
			return Unauthorized(new ProblemDetails
			{
				Status = StatusCodes.Status401Unauthorized,
				Title = "password_change_challenge_invalid",
				Detail = "Yêu cầu đổi mật khẩu lần đầu không còn hợp lệ. Vui lòng đăng nhập lại."
			});
		}

		var challengeToken = authorization[bearerPrefix.Length..].Trim();
		if (string.IsNullOrWhiteSpace(challengeToken))
		{
			return Unauthorized(new ProblemDetails
			{
				Status = StatusCodes.Status401Unauthorized,
				Title = "password_change_challenge_invalid",
				Detail = "Yêu cầu đổi mật khẩu lần đầu không còn hợp lệ. Vui lòng đăng nhập lại."
			});
		}

		var response = await passwordChangeService.ChangeFirstLoginAsync(
			challengeToken,
			request,
			cancellationToken);

		if (response is null)
		{
			return Unauthorized(new ProblemDetails
			{
				Status = StatusCodes.Status401Unauthorized,
				Title = "password_change_challenge_invalid",
				Detail = "Yêu cầu đổi mật khẩu lần đầu không còn hợp lệ. Vui lòng đăng nhập lại."
			});
		}

		return Ok(response);
	}
}
