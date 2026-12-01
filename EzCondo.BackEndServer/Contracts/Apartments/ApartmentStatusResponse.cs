using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Apartments
{
	public sealed record ApartmentStatusResponse
	(
		Guid ApartmentId,
		Guid TenantId,
		ApartmentOccupancyStatusEnum Status,
		DateTimeOffset? UpdatedAt);
}
