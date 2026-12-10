using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Apartments;

public sealed record ApartmentCreateResponse(
	Guid ApartmentId,
	Guid TenantId,
	string ApartmentNo,
	decimal AreaM2,
	int Bedroom,
	string? BuildingBlock,
	int? Floor,
	string? InternalNote,
	ApartmentOccupancyStatusEnum OccupancyStatus,
	bool HasContract,
	Guid? ResidentId,
	DateTimeOffset CreatedAt,
	DateTimeOffset? UpdatedAt);
