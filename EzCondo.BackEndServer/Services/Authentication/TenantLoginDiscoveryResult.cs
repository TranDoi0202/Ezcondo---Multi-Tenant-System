using EzCondo.BackEndServer.Services.Authentication;

public sealed record TenantLoginDiscoveryResult
(
	TenantLoginDiscoveryResponse? Value,
	LoginFailure Failure
)
{
	public bool IsSuccess =>
		Failure == LoginFailure.None && Value is not null;

	public static TenantLoginDiscoveryResult Success(
		TenantLoginDiscoveryResponse value)
		=> new(value, LoginFailure.None);

	public static TenantLoginDiscoveryResult Failed(
		LoginFailure failure)
		=> new(null, failure);
}