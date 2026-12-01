using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls
{
	public sealed record PayrollDraftUpdateResult(
		PayrollDetailUpdatedResponse? Value,
		PayrollDraftUpdateFailure Failure)
	{
		public bool IsSuccess =>
	   Failure == PayrollDraftUpdateFailure.None &&
	   Value is not null;

		public static PayrollDraftUpdateResult Success(
			PayrollDetailUpdatedResponse value)
		{
			return new(
				value,
				PayrollDraftUpdateFailure.None);
		}

		public static PayrollDraftUpdateResult Failed(
			PayrollDraftUpdateFailure failure)
		{
			return new(
				null,
				failure);
		}
	}
}
