using EzCondo.BackEndServer.Services.Authentication;

public sealed record TenantLoginResult
(
	TenantAccessTokenResponse? Value,
	LoginFailure Failure
)
{
	public bool IsSuccess =>
		Failure == LoginFailure.None && Value is not null;

	public static TenantLoginResult Success(
		TenantAccessTokenResponse value)
		=> new(value, LoginFailure.None);

	public static TenantLoginResult Failed(
		LoginFailure failure)
		=> new(null, failure);
}