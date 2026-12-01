using EzCondo.BackEndServer.Data.Entities.SchemaNotification;

namespace EzCondo.BackEndServer.Infrastructure.Notifications
{
	public interface INotificationService
	{
		void Add(Notification notification);

		Task MarkAsReadAsync(
			Guid notificationId,
			Guid recipientUserId,
			Guid tenantId,
			CancellationToken cancellationToken = default);

		Task MarkAllAsReadAsync(
			Guid recipientUserId,
			Guid tenantId,
			CancellationToken cancellationToken = default);
	}
}
