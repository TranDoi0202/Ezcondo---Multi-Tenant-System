namespace EzCondo.BackEndServer.Services.Apartments
{
	public enum UpdateApartmentFailure
	{
		None = 0,
		InvalidIdentity,
		TenantNotOperational,
		ApartmentNotFound,
		ResidentNotFound,
		ResidentNotActive,
		InvalidRequest,
		ConcurrencyConflict
	}
}
