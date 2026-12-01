using EzCondo.BackEndServer.Contracts.Staffs;

namespace EzCondo.BackEndServer.Services.Staff
{
	public interface IStaffListService
	{
		Task<StaffListResult> GetListAsync(
			GetStaffListRequest request,
			CancellationToken cancellationToken = default);
	}
}
