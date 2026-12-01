using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant;

public sealed class ApartmentVehicleRegistration
	: IAuditableEntity
{
	public Guid Id { get; set; }

	public Guid TenantId { get; set; }

	public Guid ApartmentId { get; set; }

	public VehicleTypeEnum VehicleType { get; set; }

	public int Quantity { get; set; }

	public bool IsActive { get; set; } = true;

	public Guid CreatedByStaff { get; set; }

	public Guid? UpdatedByStaff { get; set; }

	public DateTimeOffset CreatedAt { get; set; }

	public DateTimeOffset? UpdatedAt { get; set; }

	public Tenant Tenant { get; set; } = null!;

	public Apartment Apartment { get; set; } = null!;
}