using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class ServiceConfiguration()
	: EntityConfigurationBase<Service>("services", "tenant")
{
	protected override void ConfigureEntity(
		EntityTypeBuilder<Service> b)
	{
		ConfigureUuidPrimaryKey(b);
		ConfigureCreatedAt(b);
		ConfigureUpdatedAt(b);
		ConfigureIsDeleted(b);
		ConfigureDeletedAt(b);

		b.Property(x => x.Code)
			.HasMaxLength(50)
			.IsRequired();

		b.Property(x => x.Name)
			.HasMaxLength(150)
			.IsRequired();

		b.Property(x => x.Description)
			.HasMaxLength(1000)
			.IsRequired(false);

		b.Property(x => x.Price)
			.HasColumnType("numeric(18,2)")
			.IsRequired();

		b.Property(x => x.Kind)
			.HasColumnType("tenant.service_kind_enum")
			.IsRequired();

		b.Property(x => x.Status)
			.HasColumnType("tenant.service_status_enum")
			.IsRequired();

		b.HasOne(x => x.Tenant)
			.WithMany(x => x.Services)
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Restrict);

		b.HasOne(x => x.ManagerCreated)
			.WithMany(x => x.CreatedByManager)
			.HasForeignKey(x => x.CreatedByManager)
			.OnDelete(DeleteBehavior.NoAction);

		b.HasOne(x => x.ManagerUpdated)
			.WithMany(x => x.UpdatedByManager)
			.HasForeignKey(x => x.UpdatedByManager)
			.OnDelete(DeleteBehavior.NoAction);

		b.HasOne(x => x.ManagerDeleted)
			.WithMany(x => x.DeletedByManager)
			.HasForeignKey(x => x.DeletedByManager)
			.OnDelete(DeleteBehavior.NoAction);

		b.HasIndex(x => new
		{
			x.TenantId,
			x.Code
		}).IsUnique();

		b.HasAlternateKey(x => new
		{
			x.TenantId,
			x.Id
		});

		b.ToTable(t =>
		{
			t.HasCheckConstraint(
				"ck_tenant_services_price_nonnegative",
				"price >= 0");
		});
	}
}