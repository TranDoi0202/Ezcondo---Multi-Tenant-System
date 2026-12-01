namespace EzCondo.BackEndServer.Services.Contracts
{
	public sealed record GetContractContentResult(
		ContractContentStream? Value,
		GetContractContentFailure Failure)
	{
		public bool IsSuccess =>
			Failure == GetContractContentFailure.None &&
			Value is not null;

		public static GetContractContentResult Success(
			ContractContentStream value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				GetContractContentFailure.None);
		}

		public static GetContractContentResult Failed(
			GetContractContentFailure failure)
		{
			if(failure == GetContractContentFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
