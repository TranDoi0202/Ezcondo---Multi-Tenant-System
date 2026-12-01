using EzCondo.BackEndServer.Contracts.ManagementReports;

namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public sealed record CreateTenantManagementReportResult(
		TenantManagementReportResponse? Value,
		CreateTenantManagementReportFailure Failure)
	{
		public bool IsSuccess =>
			Failure == CreateTenantManagementReportFailure.None &&
			Value is not null;

		public static CreateTenantManagementReportResult Success(
			TenantManagementReportResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				CreateTenantManagementReportFailure.None);
		}

		public static CreateTenantManagementReportResult Failed(
			CreateTenantManagementReportFailure failure)
		{
			if(failure == CreateTenantManagementReportFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
