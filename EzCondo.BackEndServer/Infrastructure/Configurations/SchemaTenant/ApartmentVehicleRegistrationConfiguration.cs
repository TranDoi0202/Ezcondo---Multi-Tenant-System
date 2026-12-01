using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class ApartmentVehicleRegistrationConfiguration()
	: EntityConfigurationBase<ApartmentVehicleRegistration>(
		"apartment_vehicle_registrations",
		"tenant")
{
	protected override void ConfigureEntity(
		EntityTypeBuilder<ApartmentVehicleRegistration> b)
	{
		ConfigureUuidPrimaryKey(b);
		ConfigureCreatedAt(b);
		ConfigureUpdatedAt(b);

		b.Property(x => x.VehicleType)
			.HasColumnType("tenant.vehicle_type_enum")
			.IsRequired();

		b.Property(x => x.Quantity)
			.IsRequired();

		b.Property(x => x.IsActive)
			.IsRequired();

		b.HasOne(x => x.Tenant)
			.WithMany(x => x.VehicleRegistrations)
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Restrict);

		b.HasOne(x => x.Apartment)
			.WithMany(x => x.VehicleRegistrations)
			.HasForeignKey(x => new { x.TenantId, x.ApartmentId })
			.HasPrincipalKey(x => new { x.TenantId, x.Id })
			.OnDelete(DeleteBehavior.Restrict);

		b.HasIndex(x => new
		{
			x.TenantId,
			x.ApartmentId,
			x.VehicleType
		})
		.IsUnique()
		.HasFilter("\"is_active\" = true");

		b.ToTable(t =>
		{
			t.HasCheckConstraint(
				"ck_vehicle_registration_quantity_positive",
				"quantity > 0");
		});
	}
}