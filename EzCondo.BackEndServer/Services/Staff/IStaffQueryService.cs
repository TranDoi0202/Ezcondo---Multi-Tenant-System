using EzCondo.BackEndServer.Contracts.Staffs;

namespace EzCondo.BackEndServer.Services.Staff
{
	public interface IStaffQueryService
	{
		Task<StaffSearchResult> SearchAsync(
			SearchStaffRequest request,
			CancellationToken cancellationToken = default);
	}
}
