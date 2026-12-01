using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Apartments
{
	public sealed record ApartmentSearchItemResponse
	(
		Guid ApartmentId,
		string ApartmentNo,
		decimal AreaM2,
		int Bedroom,
		bool IsOccupied,
		ApartmentResidentSummaryResponse? CurrentResident,
		ApartmentOccupancyStatusEnum OccupancyStatus,
		DateTimeOffset CreatedAt,
		DateTimeOffset? UpdatedAt
	);
}
