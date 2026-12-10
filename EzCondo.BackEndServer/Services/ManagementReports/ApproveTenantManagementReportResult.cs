using EzCondo.BackEndServer.Contracts.ManagementReports;

namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public sealed record ApproveTenantManagementReportResult(
		ApproveTenantManagementReportResponse? Value,
		ApproveTenantManagementReportFailure Failure)
	{
		public bool IsSuccess =>
			Failure == ApproveTenantManagementReportFailure.None &&
			Value is not null;

		public static ApproveTenantManagementReportResult Success(
			ApproveTenantManagementReportResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				ApproveTenantManagementReportFailure.None);
		}

		public static ApproveTenantManagementReportResult Failed(
			ApproveTenantManagementReportFailure failure)
		{
			if(failure == ApproveTenantManagementReportFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
