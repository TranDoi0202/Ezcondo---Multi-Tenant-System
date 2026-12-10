using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Residents
{
	public sealed record ResidentDetailResponse
	(
		Guid ResidentId,
		string FullName,
		string? Email,
		string? PhoneNumber,
		string? CitizenId,
		DateOnly? DateOfBirth,
		bool EmailConfirmed,
		UserStatusEnum AccountStatus,
		DateTimeOffset CreatedAt,
		ResidentApartmentDetailResponse Apartment,
		ResidentContractDetailResponse Contract,
		string? AvatarUrl = null);

	public sealed record ResidentApartmentDetailResponse(
		Guid ApartmentId,
		string ApartmentNo,
		decimal AreaM2,
		int Bedroom,
		string? BuildingBlock,
		int? Floor,
		string? InternalNote,
		ApartmentOccupancyStatusEnum OccupancyStatus);

	public sealed record ResidentContractDetailResponse(
		Guid ContractId,
		string ContractNo,
		DateTimeOffset StartsAt,
		DateTimeOffset EndsAt,
		string OriginalFileName,
		string ContentType,
		long FileSizeBytes,
		Guid ImportedBy,
		DateTimeOffset CreatedAt);
}
