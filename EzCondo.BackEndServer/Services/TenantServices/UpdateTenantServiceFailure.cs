namespace EzCondo.BackEndServer.Services.TenantServices
{
	public enum UpdateTenantServiceFailure
	{
		None,
		InvalidIdentity,
		ServiceNotFound,
		InvalidName,
		InvalidDescription,
		InvalidPrice,
		FixedChargeNotAllowed,
		TenantNotOperational,
		PersistenceFailure
	}
}
