using EzCondo.BackEndServer.Contracts.Residents;

namespace EzCondo.BackEndServer.Services.Residents
{
	public sealed record GetResidentDetailResult(
		ResidentDetailResponse? Value,
		ResidentQueryFailure Failure)
	{
		public bool IsSuccess =>
			Failure == ResidentQueryFailure.None &&
			Value is not null;

		public static GetResidentDetailResult Success(
			ResidentDetailResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				ResidentQueryFailure.None);
		}

		public static GetResidentDetailResult Failed(
			ResidentQueryFailure failure)
		{
			if(failure == ResidentQueryFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
