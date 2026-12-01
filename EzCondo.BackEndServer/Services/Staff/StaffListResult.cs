using EzCondo.BackEndServer.Contracts.Staffs;

namespace EzCondo.BackEndServer.Services.Staff
{
	public sealed record StaffListResult(
		StaffListResponse? Value,
		StaffListFailure Failure)
	{
		public bool IsSuccess =>
			Failure == StaffListFailure.None &&
			Value is not null;

		public static StaffListResult Success(
			StaffListResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				StaffListFailure.None);
		}

		public static StaffListResult Failed(
			StaffListFailure failure)
		{
			if(failure == StaffListFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
