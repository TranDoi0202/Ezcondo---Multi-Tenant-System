namespace EzCondo.BackEndServer.Contracts.Notifications
{
	public sealed record GetNotificationListRequest
	(
		int PageNumber = 1,
		int PageSize = 20,
		bool UnreadOnly = false);
}
