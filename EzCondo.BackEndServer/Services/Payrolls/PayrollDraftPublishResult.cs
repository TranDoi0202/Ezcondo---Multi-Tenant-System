using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls
{
	public sealed record PayrollDraftPublishResult(
		PayrollDraftPublishedResponse? Value,
		PayrollDraftPublishFailure Failure)
	{
		public bool IsSuccess =>
			Failure == PayrollDraftPublishFailure.None &&
			Value is not null;

		public static PayrollDraftPublishResult Success(
			PayrollDraftPublishedResponse value)
		{
			return new(
				value,
				PayrollDraftPublishFailure.None);
		}

		public static PayrollDraftPublishResult Failed(
			PayrollDraftPublishFailure failure)
		{
			return new(
				null,
				failure);
		}
	}
}
