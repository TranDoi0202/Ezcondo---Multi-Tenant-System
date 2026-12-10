namespace EzCondo.BackEndServer.Services.TenantInformation
{
	public enum TenantInformationFailure
	{
		None = 0,
		InvalidIdentity,
		InvalidTenantRole,
		UserNotFound,
		TenantNotFound,
		TenantNotOperational,
		PersistenceFailure
	}
}
