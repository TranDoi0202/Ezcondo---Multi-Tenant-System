using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class StaffAttendanceRecordConfiguration()
	: EntityConfigurationBase<StaffAttendanceRecord>("staff_attendance_records", "tenant")
{
	protected override void ConfigureEntity(EntityTypeBuilder<StaffAttendanceRecord> b)
	{
		ConfigureUuidPrimaryKey(b);
		ConfigureCreatedAt(b);
		ConfigureUpdatedAt(b);

		b.Property(x => x.Source)
			.HasMaxLength(20)
			.IsRequired();

		b.Property(x => x.AttendanceDate)
			.HasColumnType("date")
			.IsRequired();

		b.Property(x => x.CheckInAt)
			.HasColumnType("timestamptz")
			.IsRequired();

		b.HasOne(x => x.Tenant)
			.WithMany()
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Restrict);

		b.HasOne(x => x.Staff)
			.WithMany()
			.HasForeignKey(x => x.StaffId)
			.OnDelete(DeleteBehavior.Restrict);

		b.HasOne(x => x.AttendanceQrSession)
			.WithMany()
			.HasForeignKey(x => x.AttendanceQrSessionId)
			.OnDelete(DeleteBehavior.Restrict);

		b.HasIndex(x => new { x.TenantId, x.StaffId, x.AttendanceDate })
			.IsUnique();

		b.HasIndex(x => new { x.TenantId, x.StaffId, x.ClientRequestId })
			.IsUnique();

		b.HasIndex(x => new { x.TenantId, x.AttendanceDate });
	}
}
