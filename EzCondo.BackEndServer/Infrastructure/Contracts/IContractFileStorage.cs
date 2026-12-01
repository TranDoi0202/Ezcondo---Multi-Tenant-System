namespace EzCondo.BackEndServer.Infrastructure.Contracts
{
	public interface IContractFileStorage
	{
		Task<StoredContractFile> SaveAsync(
		Guid tenantId,
		Guid contractId,
		IFormFile file,
		string extension,
		string contentType,
		CancellationToken cancellationToken = default);

		Task DeleteAsync(
			string storageKey,
			CancellationToken cancellationToken = default);

		Task<StoredContractContent?> OpenReadAsync(
			string storageKey,
			CancellationToken cancellationToken = default);
	}
}
