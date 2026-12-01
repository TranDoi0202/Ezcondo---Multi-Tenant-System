using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Apartments
{
	public sealed record ApartmentUpdateResponse
	(
		Guid ApartmentId,
		Guid TenantId,
		string ApartmentNo,
		decimal AreaM2,
		int Bedroom,
		string? BuildingBlock,
		int? Floor,
		string? InternalNote,
		Guid? ApartmentRenter,
		ApartmentResidentSummaryResponse? CurrentResident,
		ApartmentOccupancyStatusEnum OccupancyStatus,
		DateTimeOffset CreatedAt,
		DateTimeOffset? UpdatedAt
	);
}
