using EzCondo.BackEndServer.Contracts.Apartments;

namespace EzCondo.BackEndServer.Services.Apartments
{
	public interface IApartmentUpdateService
	{
		Task<UpdateApartmentResult> UpdateAsync(
			Guid ApartmentId,
			UpdateApartmentRequest request,
			CancellationToken cancellationToken = default);
	}
}
