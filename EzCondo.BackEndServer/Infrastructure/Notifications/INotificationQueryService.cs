using EzCondo.BackEndServer.Contracts.Notifications;

namespace EzCondo.BackEndServer.Infrastructure.Notifications
{
	public interface INotificationQueryService
	{
		Task<NotificationListResult> GetListAsync(
			GetNotificationListRequest request,
			CancellationToken cancellationToken = default);
	}
}
