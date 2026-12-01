namespace EzCondo.BackEndServer.Infrastructure.Contracts
{
	public interface IContractFileValidator
	{
		Task<ContractFileValidationResult> ValidateAsync(
			IFormFile? file,
			CancellationToken cancellationToken = default);
	}
}
