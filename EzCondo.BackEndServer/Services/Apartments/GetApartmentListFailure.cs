namespace EzCondo.BackEndServer.Services.Apartments;

public enum GetApartmentListFailure
{
	None = 0,
	InvalidIdentity,
	TenantNotOperational,
	PersistenceFailure
}
