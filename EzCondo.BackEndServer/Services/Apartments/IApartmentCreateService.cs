using EzCondo.BackEndServer.Contracts.Apartments;

namespace EzCondo.BackEndServer.Services.Apartments;

public interface IApartmentCreateService
{
	Task<CreateApartmentResult> CreateAsync(
		CreateApartmentRequest request,
		CancellationToken cancellationToken = default);
}
