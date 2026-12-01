using EzCondo.BackEndServer.Contracts.ManagementReports;

namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public sealed record SubmitTenantManagementReportResult(
		SubmitTenantManagementReportResponse? Value,
		SubmitTenantManagementReportFailure Failure)
	{
		public bool IsSuccess =>
				Failure == SubmitTenantManagementReportFailure.None &&
			Value is not null;

		public static SubmitTenantManagementReportResult Success(
			SubmitTenantManagementReportResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				SubmitTenantManagementReportFailure.None);
		}

		public static SubmitTenantManagementReportResult Failed(
			SubmitTenantManagementReportFailure failure)
		{
			if(failure == SubmitTenantManagementReportFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
