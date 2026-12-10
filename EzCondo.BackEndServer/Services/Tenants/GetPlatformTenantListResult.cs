using EzCondo.BackEndServer.Contracts.Tenants;

namespace EzCondo.BackEndServer.Services.Tenants;

public sealed record GetPlatformTenantListResult(
	PlatformTenantListResponse? Value,
	GetPlatformTenantListFailure Failure)
{
	public bool IsSuccess =>
		Failure == GetPlatformTenantListFailure.None &&
		Value is not null;

	public static GetPlatformTenantListResult Success(
		PlatformTenantListResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);
		return new(value, GetPlatformTenantListFailure.None);
	}

	public static GetPlatformTenantListResult Failed(
		GetPlatformTenantListFailure failure)
	{
		if (failure == GetPlatformTenantListFailure.None)
		{
			throw new ArgumentException(
				"Kết quả thất bại phải có nguyên nhân.",
				nameof(failure));
		}

		return new(null, failure);
	}
}
