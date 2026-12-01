using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums
{
	public enum ComplaintStatusEnum
	{
		[PgName("submitted")]
		Submitted,

		[PgName("acknowledged")]
		Acknowledged,

		[PgName("rejected")]
		Rejected,

		[PgName("resolved")]
		Resolved
	}
}
