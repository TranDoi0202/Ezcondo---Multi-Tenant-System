using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums
{
	public enum StaffStatusEnum
	{
		[PgName("working")]
		Working,

		[PgName("resigned")]
		Resigned
	}
}
