namespace EzCondo.BackEndServer.Services.Contracts
{
	public enum GetApartmentContractsFailure
	{
		None = 0,
		InvalidIdentity,
		TenantNotOperational,
		ApartmentNotFound
	}
}
