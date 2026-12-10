using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums
{
	public enum TenantManagementReportStatusEnum
	{
		[PgName("draft")]
		Draft,

		[PgName("submitted")]
		Submitted,

		[PgName("approved")]
		Approved
	}
}
