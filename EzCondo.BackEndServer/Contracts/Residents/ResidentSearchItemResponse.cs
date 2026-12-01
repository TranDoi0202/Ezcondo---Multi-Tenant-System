namespace EzCondo.BackEndServer.Contracts.Residents
{
	public sealed record ResidentSearchItemResponse
	(
		Guid ResidentId,
		string FullName,
		string? Email,
		string? PhoneNumber,
		string? CitizenIdMasked,
		Guid ApartmentId,
		string ApartmentNo,
		string? BuildingBlock,
		int? Floor,
		Guid ContractId,
		string ContractNo,
		DateTimeOffset ContractEndsAt
	);
}
