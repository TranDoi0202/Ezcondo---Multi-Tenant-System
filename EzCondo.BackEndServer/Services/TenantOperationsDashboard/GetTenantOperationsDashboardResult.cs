using EzCondo.BackEndServer.Contracts.TenantOperationsDashboard;

namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard
{
	public sealed record GetTenantOperationsDashboardResult(
		TenantOperationsDashboardResponse? Value,
		GetTenantOperationsDashboardFailure Failure)
	{
		public bool IsSuccess =>
			Failure == GetTenantOperationsDashboardFailure.None &&
			Value is not null;

		public static GetTenantOperationsDashboardResult Success(
			TenantOperationsDashboardResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				GetTenantOperationsDashboardFailure.None);
		}

		public static GetTenantOperationsDashboardResult Failed(
			GetTenantOperationsDashboardFailure failure)
		{
			if(failure == GetTenantOperationsDashboardFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
