namespace EzCondo.BackEndServer.Contracts.Notifications
{
	public sealed record NotificationListItemResponse
	(
		Guid Id,
		string Type,
		string Title,
		string Body,
		string? ReferenceType,
		Guid? ReferenceId,
		DateTimeOffset CreatedAt,
		DateTimeOffset? ReadAt);

	public sealed record NotificationListResponse(
		int PageNumber,
		int PageSize,
		int TotalCount,
		int TotalPages,
		int UnreadCount,
		IReadOnlyList<NotificationListItemResponse> Items);
}
