using EzCondo.BackEndServer.Contracts.Apartments;

namespace EzCondo.BackEndServer.Services.Apartments
{
	public interface IApartmentQueryService
	{
		Task<SearchApartmentsResult> SearchAsync(
			SearchApartmentsRequest request,
			CancellationToken cancellationToken = default);
	}
}
