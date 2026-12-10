using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums;

// Kept for compiling historical migrations; not mapped by the current model.
public enum PayrollDisbursementStatus
{
	[PgName("ready")] Ready,
	[PgName("issuing")] Issuing,
	[PgName("processing")] Processing,
	[PgName("partially_succeeded")] PartiallySucceeded,
	[PgName("succeeded")] Succeeded,
	[PgName("failed")] Failed
}
