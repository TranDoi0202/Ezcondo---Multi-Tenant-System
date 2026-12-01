using EzCondo.BackEndServer.Contracts.Residents;

namespace EzCondo.BackEndServer.Services.Residents
{
	public interface IResidentQueryService
	{
		Task<SearchResidentsResult> SearchAsync(
			SearchResidentsRequest request,
			CancellationToken cancellationToken = default);

		Task<GetResidentDetailResult> GetDetailAsync(
			Guid residentId,
			CancellationToken cancellationToken = default);
	}
}
