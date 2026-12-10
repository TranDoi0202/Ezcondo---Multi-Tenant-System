namespace EzCondo.BackEndServer.Services.TenantServices
{
	public enum GetTenantServiceListFailure
	{
		None,
		InvalidIdentity,
		TenatNotOperational,
		PersistenceFailure
	}
}
