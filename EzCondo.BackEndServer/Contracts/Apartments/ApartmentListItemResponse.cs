using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Apartments;

public sealed record ApartmentListItemResponse(
	Guid ApartmentId,
	Guid TenantId,
	string ApartmentNo,
	decimal AreaM2,
	int Bedroom,
	string? BuildingBlock,
	int? Floor,
	string? InternalNote,
	Guid? ResidentId,
	ApartmentResidentSummaryResponse? CurrentResident,
	ApartmentOccupancyStatusEnum OccupancyStatus,
	DateTimeOffset CreatedAt,
	DateTimeOffset? UpdatedAt);
