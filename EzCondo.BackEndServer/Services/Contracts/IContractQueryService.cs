using EzCondo.BackEndServer.Contracts.Contracts;

namespace EzCondo.BackEndServer.Services.Contracts
{
	public interface IContractQueryService
	{
		Task<GetApartmentContractsResult> GetApartmentContractsAsync(
			Guid apartmentId,
			GetApartmentContractsRequest request,
			CancellationToken cancellationToken = default);

		Task<GetContractContentResult> GetContractContentAsync(
			Guid apartmentId,
			Guid contractId,
			CancellationToken cancellationToken = default);
	}
}
