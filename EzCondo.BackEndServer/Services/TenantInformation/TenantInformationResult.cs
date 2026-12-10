using EzCondo.BackEndServer.Contracts.TenantInformation;

namespace EzCondo.BackEndServer.Services.TenantInformation;

public sealed record TenantInformationResult(
	TenantInformationResponse? Value,
	TenantInformationFailure Failure)
{
	public bool IsSuccess =>
		Failure == TenantInformationFailure.None &&
		Value is not null;

	public static TenantInformationResult Success(
		TenantInformationResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(
			value,
			TenantInformationFailure.None);
	}

	public static TenantInformationResult Failed(
		TenantInformationFailure failure)
	{
		if (failure == TenantInformationFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(null, failure);
	}
}