using EzCondo.BackEndServer.Contracts.Notifications;

namespace EzCondo.BackEndServer.Infrastructure.Notifications
{
	public enum NotificationListFailure
	{
		None,
		InvalidRequest,
		InvalidIdentity,
		TenantNotOperational
	}

	public sealed record NotificationListResult(
		NotificationListResponse? Value,
		NotificationListFailure Failure)
	{
		public bool IsSuccess =>
			Failure == NotificationListFailure.None;

		public static NotificationListResult Success(
			NotificationListResponse value) =>
			new(value, NotificationListFailure.None);

		public static NotificationListResult Failed(
			NotificationListFailure failure) =>
			new(null, failure);
	}
}
