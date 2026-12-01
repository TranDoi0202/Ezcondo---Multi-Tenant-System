using EzCondo.BackEndServer.Contracts.Complaints;

namespace EzCondo.BackEndServer.Services.Complaints
{
	public sealed record GetComplaintListResult(
		ComplaintListResponse? Value,
		ComplaintListFailure Failure)
	{
		public bool IsSuccess =>
			Failure == ComplaintListFailure.None &&
			Value is not null;

		public static GetComplaintListResult Success(
			ComplaintListResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				ComplaintListFailure.None);
		}

		public static GetComplaintListResult Failed(
			ComplaintListFailure failure)
		{
			if(failure == ComplaintListFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
