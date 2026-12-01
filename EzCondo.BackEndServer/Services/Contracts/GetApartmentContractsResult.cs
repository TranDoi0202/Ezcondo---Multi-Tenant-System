using EzCondo.BackEndServer.Contracts.Contracts;

namespace EzCondo.BackEndServer.Services.Contracts
{
	public sealed record GetApartmentContractsResult(
		ApartmentContractsResponse? Value,
		GetApartmentContractsFailure Failure)
	{
		public bool IsSuccess =>
			Failure == GetApartmentContractsFailure.None &&
			Value is not null;

		public static GetApartmentContractsResult Success(
			ApartmentContractsResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				GetApartmentContractsFailure.None);
		}

		public static GetApartmentContractsResult Failed(
			GetApartmentContractsFailure failure)
		{
			if(failure == GetApartmentContractsFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
