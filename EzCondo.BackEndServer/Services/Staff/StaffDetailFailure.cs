namespace EzCondo.BackEndServer.Services.Staff
{
	public enum StaffDetailFailure
	{
		None = 0,
		InvalidRequest,
		InvalidIdentity,
		TenantNotOperational,
		StaffNotFound
	}
}
