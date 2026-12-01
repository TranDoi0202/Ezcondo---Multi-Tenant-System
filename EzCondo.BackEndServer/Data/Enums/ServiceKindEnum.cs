using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums
{
	public enum ServiceKindEnum
	{
		[PgName("fixed_charge")]
		FixedCharge = 0,

		[PgName("optional_facility")]
		OptionalFacility = 1
	}
}
