using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls
{
	public sealed record PayrollSubmitResult(
		PayrollSubmittedResponse? Value,
		PayrollSubmitFailure Failure)
	{
		public bool IsSuccess =>
			Failure == PayrollSubmitFailure.None &&
			Value is not null;

		public static PayrollSubmitResult Success(
			PayrollSubmittedResponse value)
		{
			return new(
				value,
				PayrollSubmitFailure.None);
		}

		public static PayrollSubmitResult Failed(
			PayrollSubmitFailure failure)
		{
			return new(
				null,
				failure);
		}
	}
}
