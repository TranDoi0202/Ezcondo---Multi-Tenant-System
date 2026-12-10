namespace EzCondo.BackEndServer.Services.TenantInformation
{
	public interface ITenantInformationService
	{
		Task<TenantInformationResult> GetAsync(
		CancellationToken cancellationToken = default);
	}
}
