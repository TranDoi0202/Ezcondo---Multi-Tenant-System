using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class AttendanceQrSessionConfiguration()
	: EntityConfigurationBase<AttendanceQrSession>("attendance_qr_sessions", "tenant")
{
	protected override void ConfigureEntity(EntityTypeBuilder<AttendanceQrSession> b)
	{
		ConfigureUuidPrimaryKey(b);
		ConfigureCreatedAt(b);
		ConfigureUpdatedAt(b);

		b.Property(x => x.TokenHash)
			.HasMaxLength(64)
			.IsRequired();

		b.Property(x => x.BusinessDate)
			.HasColumnType("date")
			.IsRequired();

		b.Property(x => x.IssuedAt)
			.HasColumnType("timestamptz")
			.IsRequired();

		b.Property(x => x.ExpiresAt)
			.HasColumnType("timestamptz")
			.IsRequired();

		b.HasOne(x => x.Tenant)
			.WithMany()
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Restrict);

		b.HasIndex(x => x.TokenHash)
			.IsUnique();

		b.HasIndex(x => new { x.TenantId, x.BusinessDate, x.ExpiresAt });
	}
}
