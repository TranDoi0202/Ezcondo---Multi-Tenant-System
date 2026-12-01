namespace EzCondo.BackEndServer.Services.Contracts
{
	public enum GetContractContentFailure
	{
		None = 0,
		InvalidIdentity,
		TenantNotOperational,
		ApartmentNotFound,
		ContractNotFound,
		FileMissing,
		InvalidFileMetadata,
		StorageFailed
	}
}
