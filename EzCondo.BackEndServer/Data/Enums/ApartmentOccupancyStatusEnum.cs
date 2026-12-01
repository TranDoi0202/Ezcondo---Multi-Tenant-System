using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums
{
	public enum ApartmentOccupancyStatusEnum
	{
		[PgName("available")]
		Available,

		[PgName("occupied")]
		Occupied,

		[PgName("maintenance")]
		Maintenance
	}
}
