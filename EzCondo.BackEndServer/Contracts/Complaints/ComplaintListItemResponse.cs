using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Complaints
{
	public sealed record ComplaintListItemResponse
	(
		Guid ComplaintId,
		string Title,
		string Message,
		ComplaintStatusEnum Status,
		DateTimeOffset CreatedAt,
		DateTimeOffset? UpdatedAt,
		DateTimeOffset? ResolvedAt,
		Guid ResidentId,
		string ResidentFullName,
		string? ResidentEmail,
		string? ResidentPhoneNumber,
		Guid? ReceivedByStaffId,
		string? ReceivedByStaffName);
}
