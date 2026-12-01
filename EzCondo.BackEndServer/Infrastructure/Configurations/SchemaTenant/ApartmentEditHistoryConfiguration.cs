using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class ApartmentEditHistoryConfiguration()
	: EntityConfigurationBase<ApartmentEditHistory>(
		"apartment_edit_histories",
		"tenant")
{
	protected override void ConfigureEntity(
		EntityTypeBuilder<ApartmentEditHistory> b)
	{
		ConfigureUuidPrimaryKey(b);
		ConfigureCreatedAt(b);

		b.Property(x => x.Reason)
			.HasMaxLength(500)
			.IsRequired();

		b.Property(x => x.ChangedFieldsJson)
			.HasColumnType("jsonb")
			.IsRequired();

		b.Property(x => x.BeforeValuesJson)
			.HasColumnType("jsonb")
			.IsRequired();

		b.Property(x => x.AfterValuesJson)
			.HasColumnType("jsonb")
			.IsRequired();

		b.HasOne(x => x.Tenant)
			.WithMany(x => x.ApartmentEditHistories)
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Restrict);

		b.HasOne(x => x.Apartment)
			.WithMany(x => x.EditHistories)
			.HasForeignKey(x => new
			{
				x.TenantId,
				x.ApartmentId
			})
			.HasPrincipalKey(x => new
			{
				x.TenantId,
				x.Id
			})
			.OnDelete(DeleteBehavior.Restrict);

		b.HasOne(x => x.Staff)
			.WithMany()
			.HasForeignKey(x => x.EditedByStaff)
			.OnDelete(DeleteBehavior.Restrict);

		b.HasIndex(x => new
		{
			x.TenantId,
			x.ApartmentId,
			x.CreatedAt
		});
	}
}