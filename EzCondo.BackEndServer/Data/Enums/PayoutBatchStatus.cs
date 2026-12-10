using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums;

// Kept for compiling historical migrations. The payout model is no longer part
// of the current EF model and this enum is not mapped by ApplicationDbContext.
public enum PayoutBatchStatus
{
	[PgName("created")] Created,
	[PgName("submitting")] Submitting,
	[PgName("processing")] Processing,
	[PgName("partially_succeeded")] PartiallySucceeded,
	[PgName("succeeded")] Succeeded,
	[PgName("failed")] Failed,
	[PgName("cancelled")] Cancelled
}
