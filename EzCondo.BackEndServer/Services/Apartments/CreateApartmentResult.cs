using EzCondo.BackEndServer.Contracts.Apartments;

namespace EzCondo.BackEndServer.Services.Apartments;

public sealed record CreateApartmentResult(
	ApartmentCreateResponse? Value,
	CreateApartmentFailure Failure)
{
	public bool IsSuccess =>
		Failure == CreateApartmentFailure.None &&
		Value is not null;

	public static CreateApartmentResult Success(
		ApartmentCreateResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(value, CreateApartmentFailure.None);
	}

	public static CreateApartmentResult Failed(
		CreateApartmentFailure failure)
	{
		if (failure == CreateApartmentFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(null, failure);
	}
}
