using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums
{
	public enum ServiceStatusEnum
	{
		[PgName("active")]
		Active = 0,

		[PgName("inactive")]
		Inactive = 1
	}
}
