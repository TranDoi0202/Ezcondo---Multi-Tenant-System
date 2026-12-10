using EzCondo.BackEndServer.Contracts.ManagementReports;

namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public sealed record GetTenantManagementReportResult(
		TenantManagementReportResponse? Value,
		GetTenantManagementReportFailure Failure)
	{
		public bool IsSuccess =>
			Failure == GetTenantManagementReportFailure.None &&
			Value is not null;

		public static GetTenantManagementReportResult Success(
			TenantManagementReportResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				GetTenantManagementReportFailure.None);
		}

		public static GetTenantManagementReportResult Failed(
			GetTenantManagementReportFailure failure)
		{
			if(failure == GetTenantManagementReportFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
