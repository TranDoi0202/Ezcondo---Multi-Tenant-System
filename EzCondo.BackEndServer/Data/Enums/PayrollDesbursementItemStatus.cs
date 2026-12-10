using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums;

// Kept for compiling historical migrations; not mapped by the current model.
public enum PayrollDisbursementItemStatus
{
	[PgName("ready")] Ready,
	[PgName("processing")] Processing,
	[PgName("succeeded")] Succeeded,
	[PgName("failed")] Failed
}
