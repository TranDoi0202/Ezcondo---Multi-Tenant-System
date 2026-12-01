using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls
{
	public sealed record PayrollPeriodResult(
		PayrollPeriodCreatedResponse? Value,
		PayrollCreateFailure Failure,
		IReadOnlyCollection<PayrollDataIssue> Issues)
	{
		public bool IsSuccess =>
			Failure == PayrollCreateFailure.None &&
			Value is not null;

		public static PayrollPeriodResult Success(
			PayrollPeriodCreatedResponse value)
		{
			return new(
				value,
				PayrollCreateFailure.None,
				Array.Empty<PayrollDataIssue>());
		}

		public static PayrollPeriodResult Failed(
			PayrollCreateFailure failure,
			IReadOnlyCollection<PayrollDataIssue>? issues = null)
		{
			return new(
				null, failure,
				issues ?? Array.Empty<PayrollDataIssue>());
		}
	}
}
