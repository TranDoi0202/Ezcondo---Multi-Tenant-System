using EzCondo.BackEndServer.Contracts.Staffs;

namespace EzCondo.BackEndServer.Services.Staff
{
	public sealed record StaffDetailResult(
		StaffDetailResponse? Value,
		StaffDetailFailure Failure)
	{
		public bool IsSuccess =>
			Failure == StaffDetailFailure.None &&
			Value is not null;

		public static StaffDetailResult Success(
			StaffDetailResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				StaffDetailFailure.None);
		}

		public static StaffDetailResult Failed(
			StaffDetailFailure failure)
		{
			if(failure == StaffDetailFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
