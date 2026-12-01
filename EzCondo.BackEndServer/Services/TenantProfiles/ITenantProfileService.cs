namespace EzCondo.BackEndServer.Services.TenantProfiles
{
	public interface ITenantProfileService
	{
		Task<TenantProfileResult> GetAsync(
			CancellationToken cancellationToken = default);
	}
}
