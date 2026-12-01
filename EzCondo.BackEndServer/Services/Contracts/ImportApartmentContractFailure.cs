namespace EzCondo.BackEndServer.Services.Contracts
{
	public enum ImportApartmentContractFailure
	{
		None = 0,
		InvalidIdentity,
		TenantNotOperational,
		ApartmentNotFound,
		ResidentNotFound,
		InvalidRequest,
		ContractNoAlreadyExists,
		ContractPeriodInvalid,
		ContractPeriodOverlaps,
		FileRequired,
		FileTooLarge,
		UnsupportedFileType,
		InvalidFileSignature,
		StorageFailed,
		ConcurrencyConflict
	}
}
