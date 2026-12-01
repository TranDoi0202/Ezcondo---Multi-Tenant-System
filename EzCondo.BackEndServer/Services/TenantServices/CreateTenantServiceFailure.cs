namespace EzCondo.BackEndServer.Services.TenantServices
{
	public enum CreateTenantServiceFailure
	{
		None,
		InvalidIdentity,
		InvalidCode,
		InvalidName,
		InvalidDescription,
		InvalidPrice,
		FixedChargeNotAllowed,
		DuplicateCode,
		TenantNotOperational,
		PersistenceFailure
	}
}
