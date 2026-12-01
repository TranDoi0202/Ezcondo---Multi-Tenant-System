using EzCondo.BackEndServer.Contracts.Contracts;

namespace EzCondo.BackEndServer.Services.Contracts
{
	public interface IContractImportService
	{
		Task<ImportApartmentContractResult> ImportAsync(
			Guid apartmentId,
			ImportApartmentContractRequest request,
			CancellationToken cancellationToken = default);
	}
}
