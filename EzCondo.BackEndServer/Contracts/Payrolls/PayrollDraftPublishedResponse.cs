using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Payrolls
{
	public sealed record PayrollDraftPublishedResponse
	(
		Guid PayrollId,
		DateOnly PayrollMonth,
		PayrollStatusEnum PayrollStatus,
		int DraftPublicationVersion,
		int DetailCount,
		int NotificationCount,
		int PayrollVersion,
		DateTimeOffset DraftPublishedAt);
}
