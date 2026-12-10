namespace EzCondo.BackEndServer.Services.Payrolls
{
	public enum PayrollApproveFailure
	{
		None = 0,
		InvalidRequest,
		InvalidIdentity,
		TenantNotOperational,
		PayrollNotFound,
		PayrollAlreadyApproved,
		PayrollNotPendingApproval,
		DetailsNotSubmittedForApproval,
		ManagerRecipientNotFound,
		VersionConflict,
		PersistenceFailure
	}
}
