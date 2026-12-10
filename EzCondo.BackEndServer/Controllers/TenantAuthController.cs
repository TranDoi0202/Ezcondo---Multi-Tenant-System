using EzCondo.BackEndServer.Contracts.Authentication.Tenant;
using EzCondo.BackEndServer.Contracts.Authentication;
using EzCondo.BackEndServer.Services.Authentication;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Route("api/tenant/auth")]
	public sealed class TenantAuthController(
		IAuthService authService,
		ILogger<TenantAuthController> logger)
		: ControllerBase
	{
		[AllowAnonymous]
		[HttpPost("login")]
		[ProducesResponseType<TenantLoginDiscoveryResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
		public async Task<ActionResult<TenantLoginDiscoveryResponse>> Login(
			[FromBody] TenantLoginRequest request,
			CancellationToken cancellationToken)
		{
			var result = await authService.LoginTenantAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			logger.LogWarning(
				"Tenant login bị từ chối. Failure: {Failure}",
				result.Failure);

			return Unauthorized(
				new ProblemDetails
				{
					Status = StatusCodes.Status401Unauthorized,
					Title = "invalid_credentials",
					Detail = "Thông tin đăng nhập không hợp lệ."
				});
		}

		[AllowAnonymous]
		[HttpPost("refresh")]
		[ProducesResponseType<TenantAccessTokenResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		public async Task<ActionResult<TenantAccessTokenResponse>> Refresh(
			[FromBody] RefreshTokenRequest request,
			CancellationToken cancellationToken)
		{
			var result = await authService.RefreshTenantAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return Unauthorized(new ProblemDetails
			{
				Status = StatusCodes.Status401Unauthorized,
				Title = "invalid_refresh_token",
				Detail = "Refresh token không hợp lệ hoặc đã hết hiệu lực."
			});
		}

		[AllowAnonymous]
		[HttpPost("login/select-tenant")]
		public async Task<ActionResult<TenantAccessTokenResponse>> SelectTenant(
			SelectTenantLoginRequest request,
			CancellationToken cancellationToken)
		{
			var result =
				await authService.SelectTenantAsync(
					request,
					cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return Unauthorized(new ProblemDetails
			{
				Status = StatusCodes.Status401Unauthorized,
				Title = "invalid_tenant_selection",
				Detail = "Không thể xác thực tài khoản trong chung cư đã chọn."
			});
		}

		[Authorize(Policy = AuthPolicies.TenantScope)]
		[HttpPost("logout")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[ProducesResponseType<ProblemDetails>(
			StatusCodes.Status401Unauthorized)]
		[ProducesResponseType(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(
			StatusCodes.Status500InternalServerError)]
		public async Task<IActionResult> Logout(
			CancellationToken cancellationToken)
		{
			var subject = User.FindFirstValue(
				AppClaimTypes.Subject);
			var tenantIdValue = User.FindFirstValue(
				AppClaimTypes.TenantId);
			var sessionIdValue = User.FindFirstValue(
				AppClaimTypes.SessionId);

			if (!Guid.TryParse(subject, out var userId) ||
				!Guid.TryParse(tenantIdValue, out _) ||
				!Guid.TryParse(sessionIdValue, out var sessionId))
			{
				return Unauthorized(new ProblemDetails
				{
					Status = StatusCodes.Status401Unauthorized,
					Title = "invalid_token",
					Detail = "Token Tenant không chứa thông tin hợp lệ."
				});
			}

			var result = await authService.LogoutCurrentSessionAsync(
				userId,
				sessionId,
				cancellationToken);

			if (result.IsSuccess)
			{
				return NoContent();
			}

			return result.Failure switch
			{
				LogoutFailure.UserNotFound =>
					Unauthorized(new ProblemDetails
					{
						Status = StatusCodes.Status401Unauthorized,
						Title = "account_not_found",
						Detail = "Không xác định được tài khoản đăng nhập."
					}),

				LogoutFailure.SessionNotFound =>
					Unauthorized(new ProblemDetails
					{
						Status = StatusCodes.Status401Unauthorized,
						Title = "session_not_found",
						Detail = "Phiên đăng nhập không còn tồn tại."
					}),

				LogoutFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "Không thể đăng xuất tài khoản."),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "Không thể đăng xuất tài khoản.")
			};
		}
	}
}
