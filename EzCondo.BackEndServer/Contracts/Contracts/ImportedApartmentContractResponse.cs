using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Contracts
{
	public sealed record ImportedApartmentContractResponse
	(
		Guid ContractId,
		Guid TenantId,
		Guid ApartmentId,
		Guid? ResidentId,
		string ContractNo,
		DateTimeOffset StartsAt,
		DateTimeOffset EndsAt,
		string OriginalFileName,
		string ContentType,
		long FileSizeBytes,
		Guid ImportedBy,
		DateTimeOffset CreatedAt,
		ApartmentOccupancyStatusEnum ApartmentStatus,
		string StatusMessage
		);
}
