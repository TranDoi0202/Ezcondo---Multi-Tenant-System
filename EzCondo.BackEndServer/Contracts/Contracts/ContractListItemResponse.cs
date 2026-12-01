namespace EzCondo.BackEndServer.Contracts.Contracts
{
	public sealed record ContractListItemResponse
	(
		Guid ContractId,
		Guid ApartmentId,
		Guid? ResidentId,
		string? ResidentName,
		string ContractNo,
		DateTimeOffset StartsAt,
		DateTimeOffset EndsAt,
		string Status,
		string OriginalFileName,
		string ContentType,
		long FileSizeBytes,
		Guid ImportedBy,
		DateTimeOffset CreatedAt);
}
