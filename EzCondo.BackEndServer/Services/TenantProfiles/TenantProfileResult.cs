using EzCondo.BackEndServer.Contracts.TenantProfiles;

namespace EzCondo.BackEndServer.Services.TenantProfiles
{
	public sealed record TenantProfileResult(
		TenantProfileResponse? Value,
		TenantProfileFailure Failure)
	{
		public bool IsSuccess =>
			Failure == TenantProfileFailure.None &&
			Value is not null;

		public static TenantProfileResult Success(
			TenantProfileResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				TenantProfileFailure.None);
		}

		public static TenantProfileResult Failed(
			TenantProfileFailure failure)
		{
			if (failure == TenantProfileFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}
				return new(null, failure);
			}
	}
}
