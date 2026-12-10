using EzCondo.BackEndServer.Contracts.ManagementReports;

namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public sealed record ListTenantManagementReportResult(
		TenantManagementReportListResponse? Value,
		ListTenantManagementReportFailure Failure)
	{
		public bool IsSuccess =>
			Failure == ListTenantManagementReportFailure.None &&
			Value is not null;

		public static ListTenantManagementReportResult Success(
			TenantManagementReportListResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				ListTenantManagementReportFailure.None);
		}

		public static ListTenantManagementReportResult Failed(
			ListTenantManagementReportFailure failure)
		{
			if(failure == ListTenantManagementReportFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
