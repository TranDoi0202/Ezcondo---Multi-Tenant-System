using EzCondo.BackEndServer.Contracts.Apartments;

namespace EzCondo.BackEndServer.Services.Apartments;

public interface IApartmentListService
{
	Task<GetApartmentListResult> GetListAsync(
		CancellationToken cancellationToken = default);
}
