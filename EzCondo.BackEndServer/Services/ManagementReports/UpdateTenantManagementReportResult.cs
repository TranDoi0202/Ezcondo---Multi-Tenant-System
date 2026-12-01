using EzCondo.BackEndServer.Contracts.ManagementReports;

namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public sealed record UpdateTenantManagementReportResult(
		TenantManagementReportResponse? Value,
		UpdateTenantManagementReportFailure Failure)
	{
		public bool IsSuccess =>
			Failure == UpdateTenantManagementReportFailure.None &&
			Value is not null;

		public static UpdateTenantManagementReportResult Success(
			TenantManagementReportResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				UpdateTenantManagementReportFailure.None);
		}

		public static UpdateTenantManagementReportResult Failed(
			UpdateTenantManagementReportFailure failure)
		{
			if(failure == UpdateTenantManagementReportFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
