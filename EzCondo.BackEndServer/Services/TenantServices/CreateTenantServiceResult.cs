using EzCondo.BackEndServer.Contracts.TenantServices;

namespace EzCondo.BackEndServer.Services.TenantServices
{
	public sealed record CreateTenantServiceResult(
		TenantServiceResponse? Value,
		CreateTenantServiceFailure Failure)
	{
		public bool IsSuccess =>
			Failure == CreateTenantServiceFailure.None &&
			Value is not null;

		public static CreateTenantServiceResult Success(
			TenantServiceResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				CreateTenantServiceFailure.None);
		}

		public static CreateTenantServiceResult Failed(
			CreateTenantServiceFailure failure)
		{
			if(failure == CreateTenantServiceFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
