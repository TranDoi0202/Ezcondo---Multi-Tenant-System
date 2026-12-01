using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums
{
	public enum VehicleTypeEnum
	{
		[PgName("bicycle")]
		Bicycle,

		[PgName("motorbike")]
		Motorbike,

		[PgName("car")]
		Car
	}
}
