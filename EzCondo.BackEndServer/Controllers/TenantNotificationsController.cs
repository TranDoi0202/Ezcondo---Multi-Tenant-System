using EzCondo.BackEndServer.Contracts.Notifications;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Infrastructure.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	public sealed class TenantNotificationsController(
		INotificationQueryService queryService,
		INotificationService notificationService)
		: ControllerBase
	{
		[HttpGet("api/tenant/notifications")]
		[Authorize(Policy = AuthPolicies.TenantNotificationRead)]
		public async Task<ActionResult<NotificationListResponse>> GetList(
			[FromQuery] GetNotificationListRequest request,
			CancellationToken cancellationToken)
		{
			var result = await queryService.GetListAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				NotificationListFailure.InvalidRequest =>
					BadRequest("Thông tin phân trang không hợp lệ."),

				NotificationListFailure.InvalidIdentity =>
					Unauthorized(),

				NotificationListFailure.TenantNotOperational =>
					Conflict("Chung cư hiện không hoạt động."),

				_ => Problem()
			};
		}

		[HttpPatch("api/tenant/notifications/{notificationId:guid}/read")]
		[Authorize(Policy = AuthPolicies.TenantNotificationRead)]
		public async Task<ActionResult> MarkAsRead(
			Guid notificationId,
			CancellationToken cancellationToken)
		{
			if(!TryGetIdentity(
				out var userId,
				out var tenantId))
			{
				return Unauthorized();
			}

			await notificationService.MarkAsReadAsync(
				notificationId,
				userId,
				tenantId,
				cancellationToken);

			return NoContent();
		}

		[HttpPatch("api/tenant/notifications/read-all")]
		[Authorize(Policy = AuthPolicies.TenantNotificationRead)]
		public async Task<IActionResult> MarkAllAsRead(
			CancellationToken cancellationToken)
		{
			if(!TryGetIdentity(
				out var userId,
				out var tenantId))
			{
				return Unauthorized();
			}

			await notificationService.MarkAllAsReadAsync(
				userId,
				tenantId,
				cancellationToken);

			return NoContent();
		}

		private bool TryGetIdentity(
			out Guid userId,
			out Guid tenantId)
		{
			userId = Guid.Empty;
			tenantId = Guid.Empty;

			return
				Guid.TryParse(
					User.FindFirst(AppClaimTypes.Subject)?.Value,
					out userId) &&

				Guid.TryParse(
					User.FindFirst(AppClaimTypes.TenantId)?.Value,
					out tenantId);
		}
	}
}
