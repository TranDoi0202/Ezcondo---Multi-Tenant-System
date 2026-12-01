using EzCondo.BackEndServer.Contracts.Apartments;

namespace EzCondo.BackEndServer.Services.Apartments
{
	public interface IApartmentStatusService
	{
		Task<UpdateApartmentStatusResult> UpdateAsync(
			Guid apartmentId,
			UpdateApartmentStatusRequest request,
			CancellationToken cancellationToken = default);
	}
}
