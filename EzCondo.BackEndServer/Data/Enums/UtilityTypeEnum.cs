using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums
{
	public enum UtilityTypeEnum
	{
		[PgName("electricity")]
		Electricity,

		[PgName("water")]
			Water
	}
}
