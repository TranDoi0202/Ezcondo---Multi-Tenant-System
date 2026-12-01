using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Complaints
{
	public sealed record ComplaintStatusUpdateResponse
	(
		Guid ComplaintId,
		ComplaintStatusEnum PreviousStatus,
		ComplaintStatusEnum NewStatus,
		DateTimeOffset UpdatedAt,
		bool NotificationQueued);
}
