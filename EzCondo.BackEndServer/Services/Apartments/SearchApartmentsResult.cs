using EzCondo.BackEndServer.Contracts.Apartments;

namespace EzCondo.BackEndServer.Services.Apartments
{
	public sealed record SearchApartmentsResult(
		ApartmentSearchResponse? Value,
		SearchApartmentsFailure Failure)
	{
		public bool IsSuccess =>
			Failure == SearchApartmentsFailure.None &&
			Value is not null;

		public static SearchApartmentsResult Success(
			ApartmentSearchResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				SearchApartmentsFailure.None);
		}

		public static SearchApartmentsResult Failed(
			SearchApartmentsFailure failure)
		{
			if(failure == SearchApartmentsFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
