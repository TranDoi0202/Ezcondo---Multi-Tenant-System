using EzCondo.BackEndServer.Contracts.Staffs;

namespace EzCondo.BackEndServer.Services.Staff
{
	public interface IStaffStatusService
	{
		Task<StaffStatusUpdateResult> UpdateStatusAsync(
			Guid StaffId,
			UpdateStaffStatusRequest request,
			CancellationToken cancellationToken = default);
	}
}
