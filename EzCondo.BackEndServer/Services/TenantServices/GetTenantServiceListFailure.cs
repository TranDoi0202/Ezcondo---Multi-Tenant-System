namespace EzCondo.BackEndServer.Services.TenantServices
{
	public enum GetTenantServiceListFailure
	{
		None,
		InvalidIdentity,
		InvalidSearch,
		InvalidFilter,
		InvalidPaging,
		TenatNotOperational,
		PersistenceFailure
	}
}
