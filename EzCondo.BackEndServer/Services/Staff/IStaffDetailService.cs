using EzCondo.BackEndServer.Contracts.Staffs;

namespace EzCondo.BackEndServer.Services.Staff
{
	public interface IStaffDetailService
	{
		Task<StaffDetailResult> GetDetailAsync(
			Guid staffId,
			GetStaffDetailRequest request,
			CancellationToken cancellationToken = default);
	}
}
