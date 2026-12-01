namespace EzCondo.BackEndServer.Services.Staff
{
	public enum StaffStatusUpdateFailure
	{
		None = 0,
		InvalidRequest,
		InvalidIdentity,
		TenantNotOperational,
		StaffNotFound,
		StaffAccountInviting,
		StaffAccountLocked,
		ConcurrencyConflict,
		PersistenceFailure
	}
}
