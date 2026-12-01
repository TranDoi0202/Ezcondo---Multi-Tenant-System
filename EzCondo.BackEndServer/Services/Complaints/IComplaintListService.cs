using EzCondo.BackEndServer.Contracts.Complaints;

namespace EzCondo.BackEndServer.Services.Complaints
{
	public interface IComplaintListService
	{
		Task<GetComplaintListResult> GetListAsync(
			GetComplaintListRequest request,
			CancellationToken cancellationToken = default);
	}
}
