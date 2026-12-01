using EzCondo.BackEndServer.Contracts.Apartments;

namespace EzCondo.BackEndServer.Services.Apartments
{
	public sealed record UpdateApartmentResult(
		ApartmentUpdateResponse? Value,
		UpdateApartmentFailure Failure)
	{
		public bool IsSuccess =>
			Failure == UpdateApartmentFailure.None &&
			Value is not null;

		public static UpdateApartmentResult Success(
			ApartmentUpdateResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				UpdateApartmentFailure.None);
		}

		public static UpdateApartmentResult Failed(
			UpdateApartmentFailure failure)
		{
			if(failure == UpdateApartmentFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
