namespace EzCondo.BackEndServer.Services.TenantProfiles
{
	public enum TenantProfileFailure
	{
		None = 0,
		InvalidIdentity,
		UserNotFound,
		InvalidTenantRole,
		TenantNotOperational,
		PersistenceFailure
	}
}
