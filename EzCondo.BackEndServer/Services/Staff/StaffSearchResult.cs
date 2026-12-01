using EzCondo.BackEndServer.Contracts.Staffs;

namespace EzCondo.BackEndServer.Services.Staff
{
	public sealed record StaffSearchResult(
		StaffSearchResponse? Value,
		StaffSearchFailure Failure)
	{
		public bool IsSuccess =>
			Failure == StaffSearchFailure.None &&
			Value is not null;

		public static StaffSearchResult Success(
			StaffSearchResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				StaffSearchFailure.None);
		}

		public static StaffSearchResult Failed(
			StaffSearchFailure failure)
		{
			if(failure == StaffSearchFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
