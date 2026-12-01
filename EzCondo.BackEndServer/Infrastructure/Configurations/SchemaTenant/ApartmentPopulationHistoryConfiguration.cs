using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class ApartmentPopulationHistoryConfiguration
	: IEntityTypeConfiguration<ApartmentPopulationHistory>
{
	public void Configure(
		EntityTypeBuilder<ApartmentPopulationHistory> builder)
	{
		builder.ToTable(
			"apartment_population_histories",
			"tenant");

		builder.HasKey(x => x.Id);

		builder.Property(x => x.PopulationCount)
			.HasColumnType("integer")
			.IsRequired();

		builder.Property(x => x.PreviousPopulationCount)
			.HasColumnType("integer");

		builder.Property(x => x.EffectiveAt)
			.HasColumnType("timestamptz")
			.IsRequired();

		builder.Property(x => x.Note)
			.HasMaxLength(1000);

		builder.Property(x => x.CreatedAt)
			.HasColumnType("timestamptz")
			.IsRequired();

		builder.ToTable(table =>
		{
			table.HasCheckConstraint(
				"CK_apartment_population_history_population_nonnegative",
				"population_count >= 0");

			table.HasCheckConstraint(
				"CK_apartment_population_history_previous_nonnegative",
				"previous_population_count IS NULL OR previous_population_count >= 0");
		});

		builder.HasOne(x => x.Tenant)
			.WithMany()
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.HasOne(x => x.Apartment)
			.WithMany()
			.HasForeignKey(x => x.ApartmentId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.HasOne(x => x.RecordedByUser)
			.WithMany()
			.HasForeignKey(x => x.RecordedByUserId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.HasIndex(x => new
		{
			x.TenantId,
			x.ApartmentId,
			x.EffectiveAt
		});
	}
}