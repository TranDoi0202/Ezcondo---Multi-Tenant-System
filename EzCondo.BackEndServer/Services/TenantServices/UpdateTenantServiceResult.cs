using EzCondo.BackEndServer.Contracts.TenantServices;

namespace EzCondo.BackEndServer.Services.TenantServices
{
	public sealed record UpdateTenantServiceResult(
		UpdateTenantServiceResponse? Value,
		UpdateTenantServiceFailure Failure)
	{
		public bool IsSuccess =>
			Failure == UpdateTenantServiceFailure.None &&
			Value is not null;

		public static UpdateTenantServiceResult Success(
			UpdateTenantServiceResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				UpdateTenantServiceFailure.None);
		}

		public static UpdateTenantServiceResult Failed(
			UpdateTenantServiceFailure failure)
		{
			if(failure == UpdateTenantServiceFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
