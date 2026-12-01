namespace EzCondo.BackEndServer.Services.Payrolls
{
	public enum PayrollDraftPublishFailure
	{
		None = 0,
		InvalidRequest,
		InvalidIdentity,
		TenantNotOperational,
		PayrollNotFound,
		PayrollNotDraft,
		NoPayrollDetails,
		InvalDetailStatus,
		EmployeeNoteNotCleared,
		StaffRecipientNotFound,
		VersionConflict,
		PersistenceFailure
	}
}
