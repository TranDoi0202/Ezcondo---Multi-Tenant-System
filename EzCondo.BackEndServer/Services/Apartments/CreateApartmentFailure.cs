namespace EzCondo.BackEndServer.Services.Apartments;

public enum CreateApartmentFailure
{
	None = 0,
	InvalidIdentity,
	TenantNotOperational,
	InvalidRequest,
	DuplicateApartmentNumber,
	PersistenceFailure
}
