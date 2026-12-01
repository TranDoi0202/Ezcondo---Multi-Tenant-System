using EzCondo.BackEndServer.Contracts.Residents;

namespace EzCondo.BackEndServer.Services.Residents
{
	public interface IResidentListService
	{
		Task<GetResidentListResult> GetListAsync(
			GetResidentListRequest request,
			CancellationToken cancellationToken = default);
	}
}
