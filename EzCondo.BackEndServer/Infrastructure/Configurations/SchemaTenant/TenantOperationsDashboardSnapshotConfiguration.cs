using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Infrastructure.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class TenantOperationsDashboardSnapshotConfiguration()
	: EntityConfigurationBase<TenantOperationsDashboardSnapshot>(
		"operations_dashboard_snapshots",
		"tenant")
{
	protected override void ConfigureEntity(
		EntityTypeBuilder<TenantOperationsDashboardSnapshot> builder)
	{
		ConfigureUuidPrimaryKey(builder);
		ConfigureCreatedAt(builder);
		ConfigureUpdatedAt(builder);

		builder.Property(x => x.TenantId)
			.IsRequired();

		builder.Property(x => x.SnapshotKey)
			.HasMaxLength(80)
			.IsRequired();

		builder.Property(x => x.PeriodYear)
			.IsRequired();

		builder.Property(x => x.PeriodQuarter)
			.IsRequired();

		builder.Property(x => x.PeriodFrom)
			.HasColumnType("date")
			.IsRequired();

		builder.Property(x => x.PeriodTo)
			.HasColumnType("date")
			.IsRequired();

		builder.Property(x => x.DataThrough)
			.HasColumnType("timestamptz")
			.IsRequired();

		builder.Property(x => x.PayloadJson)
			.HasColumnType("jsonb")
			.HasDefaultValueSql("'{}'::jsonb")
			.IsRequired();

		builder.HasOne(x => x.Tenant)
			.WithMany()
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Cascade);

		builder.HasIndex(x => new
		{
			x.TenantId,
			x.SnapshotKey
		})
		.IsUnique()
		.HasDatabaseName("ux_operations_dashboard_snapshot_tenant_key");

		builder.HasIndex(x => x.DataThrough)
			.HasDatabaseName("ix_operations_dashboard_snapshot_data_through");
	}
}