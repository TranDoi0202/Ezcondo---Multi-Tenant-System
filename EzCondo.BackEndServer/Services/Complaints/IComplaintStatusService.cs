using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Services.Complaints
{
	public interface IComplaintStatusService
	{
		Task<ComplaintStatusUpdateResult> UpdateStatusAsync(
			Guid complaintId,
			ComplaintStatusEnum targetStatus,
			CancellationToken cancellationToken = default);
	}
}
