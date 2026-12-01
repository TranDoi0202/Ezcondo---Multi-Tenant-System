using EzCondo.BackEndServer.Contracts.Residents;

namespace EzCondo.BackEndServer.Services.Residents
{
	public sealed record GetResidentListResult(
		ResidentListResponse? Value,
		GetResidentListFailure Failure)
	{
		public bool IsSuccess =>
			Failure == GetResidentListFailure.None &&
			Value is not null;

		public static GetResidentListResult Success(
			ResidentListResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				GetResidentListFailure.None);
		}

		public static GetResidentListResult Failed(
			GetResidentListFailure failure)
		{
			if(failure == GetResidentListFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
