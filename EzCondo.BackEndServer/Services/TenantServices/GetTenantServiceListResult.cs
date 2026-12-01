using EzCondo.BackEndServer.Contracts.TenantServices;

namespace EzCondo.BackEndServer.Services.TenantServices
{
	public sealed record GetTenantServiceListResult(
		TenantServiceListResponse? Value,
		GetTenantServiceListFailure Failure)
	{
		public bool IsSuccess =>
			Failure == GetTenantServiceListFailure.None &&
			Value is not null;

		public static GetTenantServiceListResult Success(
			TenantServiceListResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				GetTenantServiceListFailure.None);
		}

		public static GetTenantServiceListResult Failed(
			GetTenantServiceListFailure failure)
		{
			if(failure == GetTenantServiceListFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
