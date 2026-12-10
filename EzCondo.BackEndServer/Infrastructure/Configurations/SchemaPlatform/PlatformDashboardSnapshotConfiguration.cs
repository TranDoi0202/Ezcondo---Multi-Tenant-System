using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaPlatform;

internal sealed class PlatformDashboardSnapshotConfiguration()
	: EntityConfigurationBase<PlatformDashboardSnapshot>(
		"dashboard_snapshots",
		"platform")
{
	protected override void ConfigureEntity(
		EntityTypeBuilder<PlatformDashboardSnapshot> b)
	{
		ConfigureUuidPrimaryKey(b);
		ConfigureCreatedAt(b);
		ConfigureUpdatedAt(b);

		b.Property(x => x.SnapshotKey)
			.HasMaxLength(80)
			.IsRequired();

		b.Property(x => x.WindowStart)
			.HasColumnType("timestamptz")
			.IsRequired();

		b.Property(x => x.WindowEnd)
			.HasColumnType("timestamptz")
			.IsRequired();

		b.Property(x => x.DataThrough)
			.HasColumnType("timestamptz")
			.IsRequired();

		b.Property(x => x.PayloadJson)
			.HasColumnType("jsonb")
			.HasDefaultValueSql("'{}'::jsonb")
			.IsRequired();

		b.HasIndex(x => x.SnapshotKey)
			.IsUnique()
			.HasDatabaseName("ux_dashboard_snapshots_key");

		b.HasIndex(x => x.DataThrough)
			.HasDatabaseName("ix_dashboard_snapshots_data_through");
	}
}
