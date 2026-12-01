namespace EzCondo.BackEndServer.Services.Payrolls
{
	public enum PayrollDraftUpdateFailure
	{
		None = 0,
		InvalidRequest,
		InvalidIdentity,
		TenantNotOperational,
		PayrollNotFound,
		PayrollNotEditable,
		PayrollDetailNotFound,
		PayrollDetailStatusNotEditable,
		NetAmountNegative,
		VersionConflict,
		PersistenceFailure
	}
}
