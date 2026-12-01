namespace EzCondo.BackEndServer.Infrastructure.Contracts
{
	public enum ContractFileValidationFailure
	{
		None = 0,
		Required,
		TooLarge,
		UnsupportedType,
		InvalidSignature
	}

	public sealed record ContractFileValidationResult(
		bool IsValid,
		string? Extension,
		string? ContentType,
		ContractFileValidationFailure Failure)
	{
		public static ContractFileValidationResult Valid(
			string extension,
			string contentType)
		{
			return new(
				true,
				extension,
				contentType,
				ContractFileValidationFailure.None);
		}

		public static ContractFileValidationResult Failed(
			ContractFileValidationFailure failure)
		{
			return new(false, null, null, failure);
		}
	}
}
