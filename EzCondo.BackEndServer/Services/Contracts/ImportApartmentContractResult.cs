using EzCondo.BackEndServer.Contracts.Contracts;

namespace EzCondo.BackEndServer.Services.Contracts
{
	public sealed record ImportApartmentContractResult(
		ImportedApartmentContractResponse? Value,
		ImportApartmentContractFailure Failure)
	{
		public bool IsSuccess =>
			Failure == ImportApartmentContractFailure.None &&
			Value is not null;

		public static ImportApartmentContractResult Success(
			ImportedApartmentContractResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				ImportApartmentContractFailure.None);
		}

		public static ImportApartmentContractResult Failed(
			ImportApartmentContractFailure failure)
		{
			if(failure == ImportApartmentContractFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
