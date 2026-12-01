using EzCondo.BackEndServer.Contracts.Apartments;

namespace EzCondo.BackEndServer.Services.Apartments
{
	public sealed record UpdateApartmentStatusResult(
		ApartmentStatusResponse? Value,
		UpdateApartmentStatusFailure Failure)
	{
		public bool IsSuccess =>
			Failure == UpdateApartmentStatusFailure.None &&
			Value is not null;

		public static UpdateApartmentStatusResult Success(
			ApartmentStatusResponse value) =>
			new(value, UpdateApartmentStatusFailure.None);

		public static UpdateApartmentStatusResult Failed(
			UpdateApartmentStatusFailure failure)
		{
			if (failure == UpdateApartmentStatusFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
