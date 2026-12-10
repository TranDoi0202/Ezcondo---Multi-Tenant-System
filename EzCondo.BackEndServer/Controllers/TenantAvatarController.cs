using EzCondo.BackEndServer.Contracts.Avatars;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.Avatars;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers;

[ApiController]
[Route("api/tenant")]
[Authorize(Policy = AuthPolicies.TenantScope)]
public sealed class TenantAvatarController(
	IAvatarService avatarService)
	: ControllerBase
{
	[HttpPut("me/avatar")]
	[RequestSizeLimit(5 * 1024 * 1024)]
	[ProducesResponseType<AvatarResponse>(StatusCodes.Status200OK)]
	public async Task<ActionResult<AvatarResponse>> Update(
		[FromForm] UpdateAvatarRequest request,
		CancellationToken cancellationToken)
	{
		var result = await avatarService.UpdateAsync(request.File, cancellationToken);
		return result.IsSuccess
			? Ok(result.Value)
			: ToProblem(result.Failure);
	}

	[HttpGet("me/avatar")]
	[Produces("image/webp")]
	public Task<IActionResult> GetMine(CancellationToken cancellationToken)
		=> GetAvatar(null, cancellationToken);

	[HttpGet("users/{userId:guid}/avatar")]
	[Produces("image/webp")]
	public Task<IActionResult> GetUserAvatar(
		Guid userId,
		CancellationToken cancellationToken)
		=> GetAvatar(userId, cancellationToken);

	[HttpDelete("me/avatar")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	public async Task<IActionResult> Delete(CancellationToken cancellationToken)
	{
		var result = await avatarService.DeleteAsync(cancellationToken);
		return result.IsSuccess
			? NoContent()
			: ToProblem(result.Failure);
	}

	private async Task<IActionResult> GetAvatar(
		Guid? userId,
		CancellationToken cancellationToken)
	{
		var result = await avatarService.OpenAsync(userId, cancellationToken);
		if (!result.IsSuccess || result.Value is null)
		{
			return ToProblem(result.Failure);
		}

		return File(
			result.Value.Stream,
			result.Value.ContentType,
			enableRangeProcessing: true);
	}

	private static ObjectResult ToProblem(AvatarFailure failure)
	{
		return failure switch
		{
			AvatarFailure.InvalidIdentity => new UnauthorizedObjectResult(
				new ProblemDetails
				{
					Status = StatusCodes.Status401Unauthorized,
					Title = "invalid_identity",
					Detail = "Phiên đăng nhập không hợp lệ."
				}),

			AvatarFailure.UserNotFound or AvatarFailure.NotFound => new NotFoundObjectResult(
				new ProblemDetails
				{
					Status = StatusCodes.Status404NotFound,
					Title = "avatar_not_found",
					Detail = "Không tìm thấy ảnh đại diện."
				}),

			AvatarFailure.Required => new BadRequestObjectResult(
				new ProblemDetails
				{
					Status = StatusCodes.Status400BadRequest,
					Title = "avatar_required",
					Detail = "Vui lòng chọn ảnh đại diện."
				}),

			AvatarFailure.UnsupportedType => new ObjectResult(
				new ProblemDetails
				{
					Status = StatusCodes.Status415UnsupportedMediaType,
					Title = "avatar_unsupported_type",
					Detail = "Chỉ hỗ trợ ảnh JPG, PNG hoặc WEBP."
				})
			{
				StatusCode = StatusCodes.Status415UnsupportedMediaType
			},

			AvatarFailure.TooLarge => new ObjectResult(
				new ProblemDetails
				{
					Status = StatusCodes.Status413PayloadTooLarge,
					Title = "avatar_too_large",
					Detail = "Ảnh đại diện không được vượt quá 5 MB."
				})
			{
				StatusCode = StatusCodes.Status413PayloadTooLarge
			},

			AvatarFailure.InvalidImage => new BadRequestObjectResult(
				new ProblemDetails
				{
					Status = StatusCodes.Status400BadRequest,
					Title = "avatar_invalid_image",
					Detail = "File đã chọn không phải ảnh hợp lệ."
				}),

			_ => new ObjectResult(
				new ProblemDetails
				{
					Status = StatusCodes.Status500InternalServerError,
					Title = "avatar_failed",
					Detail = "Không thể xử lý ảnh đại diện."
				})
			{
				StatusCode = StatusCodes.Status500InternalServerError
			}
		};
	}
}
