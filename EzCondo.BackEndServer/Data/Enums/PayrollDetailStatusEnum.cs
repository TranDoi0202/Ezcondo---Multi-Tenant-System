using NpgsqlTypes;

namespace EzCondo.BackEndServer.Data.Enums
{
	public enum PayrollDetailStatusEnum
	{
		[PgName("draft")]
		Draft,

		[PgName("employee_review")]
		EmployeeReview,

		[PgName("employee_confirmed")]
		EmployeeConfirmed,

		[PgName("needs_manager_revision")]
		NeedsManagerRevision,

		[PgName("submitted_for_owner_approval")]
		SubmittedForOwnerApproval,

		[PgName("approved")]
		Approved,

		[PgName("rejected")]
		Rejected
	}
}
