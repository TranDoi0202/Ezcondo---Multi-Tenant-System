using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Residents
{
	public record ResidentListItemResponse
	(
		Guid ResidentId,
		string FullName,
		string? Email,
		string? PhoneNumber,
		string? CitizentIdMasked,
		UserStatusEnum AccountStatus,
		Guid ApartmentId,
		string ApartmentNo,
		string? BuildingBlock,
		int? Floor,
		Guid ContractId,
		string ContractNo,
		DateTimeOffset ContractStartsAt,
		DateTimeOffset ContractEndsAt
	);
}
