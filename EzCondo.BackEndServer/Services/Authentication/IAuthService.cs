using EzCondo.BackEndServer.Contracts.Authentication;
using EzCondo.BackEndServer.Contracts.Authentication.Platform;
using EzCondo.BackEndServer.Contracts.Authentication.Tenant;

namespace EzCondo.BackEndServer.Services.Authentication
{
	public interface IAuthService
	{
		Task<PlatformLoginResult> LoginPlatformAsync(
			PlatformLoginRequest request,
			CancellationToken cancellationToken = default);

		Task<PlatformLoginResult> RefreshPlatformAsync(
			RefreshTokenRequest request,
			CancellationToken cancellationToken = default);

		Task<TenantLoginDiscoveryResult> LoginTenantAsync(
			TenantLoginRequest request,
			CancellationToken cancellationToken = default);

		Task<LogoutResult> LogoutCurrentSessionAsync(
			Guid userId,
			Guid sessionId,
			CancellationToken cancellationToken = default);

		Task<TenantLoginResult> SelectTenantAsync(
			SelectTenantLoginRequest request,
			CancellationToken cancellationToken = default);

		Task<TenantLoginResult> RefreshTenantAsync(
			RefreshTokenRequest request,
			CancellationToken cancellationToken = default);
	}
}
