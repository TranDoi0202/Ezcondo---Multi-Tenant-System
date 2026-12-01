using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class ApartmentUtilityReadingConfiguration()
	: EntityConfigurationBase<ApartmentUtilityReading>(
		"apartment_utility_readings",
		"tenant")
{
	protected override void ConfigureEntity(
		EntityTypeBuilder<ApartmentUtilityReading> b)
	{
		ConfigureUuidPrimaryKey(b);
		ConfigureCreatedAt(b);
		ConfigureUpdatedAt(b);

		b.Property(x => x.UtilityType)
			.HasColumnType("tenant.utility_type_enum")
			.IsRequired();

		b.Property(x => x.BillingPeriod)
			.HasColumnType("date")
			.IsRequired();

		b.Property(x => x.PreviousReading)
			.HasPrecision(18, 3)
			.IsRequired();

		b.Property(x => x.CurrentReading)
			.HasPrecision(18, 3)
			.IsRequired();

		b.Property(x => x.Source)
			.HasMaxLength(30)
			.IsRequired();

		b.HasOne(x => x.Tenant)
			.WithMany(x => x.UtilityReadings)
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Restrict);

		b.HasOne(x => x.Apartment)
			.WithMany(x => x.UtilityReadings)
			.HasForeignKey(x => new { x.TenantId, x.ApartmentId })
			.HasPrincipalKey(x => new { x.TenantId, x.Id })
			.OnDelete(DeleteBehavior.Restrict);

		b.HasIndex(x => new
		{
			x.TenantId,
			x.ApartmentId,
			x.UtilityType,
			x.BillingPeriod
		})
		.IsUnique();

		b.ToTable(t =>
		{
			t.HasCheckConstraint(
				"ck_utility_reading_previous_nonnegative",
				"previous_reading >= 0");

			t.HasCheckConstraint(
				"ck_utility_reading_current_nonnegative",
				"current_reading >= 0");

			t.HasCheckConstraint(
				"ck_utility_reading_current_gte_previous",
				"current_reading >= previous_reading");
		});
	}
}