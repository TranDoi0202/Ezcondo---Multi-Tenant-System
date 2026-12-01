using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class ContractConfiguration()
	: EntityConfigurationBase<Contract>("contracts", "tenant")
{
	protected override void ConfigureEntity(EntityTypeBuilder<Contract> b)
	{
		ConfigureUuidPrimaryKey(b);
		ConfigureIsDeleted(b);
		ConfigureDeletedAt(b);
		ConfigureCreatedAt(b);
		ConfigureUpdatedAt(b);

		b.Property(x => x.ContractNo)
			.HasMaxLength(80)
			.IsRequired();

		b.Property(x => x.StorageKey)
			.HasMaxLength(500)
			.IsRequired();

		b.Property(x => x.OriginalFileName)
			.HasMaxLength(255)
			.IsRequired();

		b.Property(x => x.ContentType)
			.HasMaxLength(100)
			.IsRequired();

		b.Property(x => x.FileSizeBytes)
			.IsRequired();

		b.Property(x => x.Sha256Hash)
			.HasMaxLength(64)
			.IsRequired();

		b.Property(x => x.StartsAt)
			.HasColumnType("timestamptz")
			.IsRequired();

		b.Property(x => x.EndsAt)
			.HasColumnType("timestamptz")
			.IsRequired();

		b.ToTable(t =>
		{
			t.HasCheckConstraint(
				"ck_contracts_period",
				"ends_at > starts_at");

			t.HasCheckConstraint(
				"ck_contracts_file_size_positive",
				"file_size_bytes > 0");
		});

		b.HasOne(x => x.Tenant)
			.WithMany(x => x.Contracts)
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Restrict);

		b.HasOne(x => x.Apartment)
			.WithMany(x => x.Contracts)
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
			.OnDelete(DeleteBehavior.NoAction);

		b.HasOne(x => x.Resident)
			.WithMany(x => x.ResidentContracts)
			.HasForeignKey(x => x.ResidentId)
			.OnDelete(DeleteBehavior.NoAction);

		b.HasOne(x => x.StaffImported)
			.WithMany(x => x.Contracts)
			.HasForeignKey(x => x.ImportedBy)
			.OnDelete(DeleteBehavior.NoAction);

		b.HasIndex(x => new
		{
			x.TenantId,
			x.ContractNo
		})
		.IsUnique()
		.HasFilter("\"is_deleted\" = false");

		b.HasIndex(x => new
		{
			x.TenantId,
			x.ApartmentId,
			x.StartsAt,
			x.EndsAt
		});
	}
}