using EzCondo.BackEndServer.Contracts.Apartments;

namespace EzCondo.BackEndServer.Services.Apartments;

public sealed record GetApartmentListResult(
	ApartmentListResponse? Value,
	GetApartmentListFailure Failure)
{
	public bool IsSuccess =>
		Failure == GetApartmentListFailure.None &&
		Value is not null;

	public static GetApartmentListResult Success(
		ApartmentListResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(value, GetApartmentListFailure.None);
	}

	public static GetApartmentListResult Failed(
		GetApartmentListFailure failure)
	{
		if (failure == GetApartmentListFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(null, failure);
	}
}
