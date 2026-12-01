using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaNotification;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Infrastructure.Notifications
{
	public sealed class NotificationService(
		ApplicationDbContext dbcontext)
		: INotificationService
	{
		public void Add(Notification notificaion)
		{
			dbcontext.Notifications.Add(notificaion);
		}

		public async Task MarkAllAsReadAsync(
			Guid recipientUserId, 
			Guid tenantId, 
			CancellationToken cancellationToken = default)
		{
			await dbcontext.Notifications
				.Where(x =>
					x.RecipientUserId == recipientUserId &&
					x.TenantId == tenantId &&
					x.ReadAt == null)
				.ExecuteUpdateAsync(
					setters => setters
						.SetProperty(
							x => x.ReadAt,
							DateTimeOffset.UtcNow),
					cancellationToken);
		}

		public async Task MarkAsReadAsync(
			Guid notificationId, 
			Guid recipientUserId, 
			Guid tenantId, 
			CancellationToken cancellationToken = default)
		{
			var notification = await dbcontext.Notifications
				.FirstOrDefaultAsync(x =>
					x.Id == notificationId &&
					x.RecipientUserId == recipientUserId &&
					x.TenantId == tenantId &&
					x.ReadAt == null,
				cancellationToken);

			if(notification is null)
			{
				return;
			}

			notification.ReadAt = DateTimeOffset.UtcNow;

			await dbcontext.SaveChangesAsync(cancellationToken);
		}
	}
}
