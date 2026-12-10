using EzCondo.BackEndServer.Contracts.Managers;

namespace EzCondo.BackEndServer.Services.Managers
{
	public sealed record ManagerProfileReadResult
	(
		ManagerProfileDetailResponse? Value,
		ManagerProfileReadFailure Failure)
	{
		public bool IsSuccess =>
			Failure == ManagerProfileReadFailure.None &&
			Value is not null;

		public static ManagerProfileReadResult Success(
			ManagerProfileDetailResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);
			return new(value, ManagerProfileReadFailure.None);
		}

		public static ManagerProfileReadResult Failed(
			ManagerProfileReadFailure failure)
		{
			if (failure == ManagerProfileReadFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
