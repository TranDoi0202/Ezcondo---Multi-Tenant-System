using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums
{
	public enum ApartmentOccupancyStatusEnum
	{
		[PgName("available")]
		Available,

		[PgName("contracted")]
		Contracted,

		[PgName("resident_assigned")]
		ResidentAssigned,

		[PgName("maintenance")]
		Maintenance
	}
}
