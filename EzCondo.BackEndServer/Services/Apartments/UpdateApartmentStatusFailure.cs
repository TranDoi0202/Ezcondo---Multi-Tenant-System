namespace EzCondo.BackEndServer.Services.Apartments
{
	public enum UpdateApartmentStatusFailure
	{
		None = 0,
		InvalidIdentity,
		TenantNotOperational,
		ApartmentNotFound,
		ApartmentHasResident,
		ContractedOrResidentAssignedMustBeSetByWorkflow,
		InvalidRequest,
		ConcurrencyConflict
	}
}
