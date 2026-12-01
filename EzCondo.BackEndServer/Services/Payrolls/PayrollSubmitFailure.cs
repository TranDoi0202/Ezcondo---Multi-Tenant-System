namespace EzCondo.BackEndServer.Services.Payrolls
{
	public enum PayrollSubmitFailure
	{
		None = 0,
		InvalidRequest,
		InvalidIdentity,
		TenantNotOperational,
		PayrollNotFound,
		PayrollNotSubmittable,
		DetailsNotEmployeeConfirmed,
		TenantAdminNotFound,
		VersionConflict,
		PersistenceFailure
	}
}
