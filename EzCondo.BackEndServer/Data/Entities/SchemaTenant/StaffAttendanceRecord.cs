using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant;

/// <summary>
/// Bản ghi chấm công bất biến được tạo sau khi nhân viên quét QR hợp lệ.
/// </summary>
public sealed class StaffAttendanceRecord : IAuditableEntity
{
	public Guid Id { get; set; }

	public Guid TenantId { get; set; }

	public Guid StaffId { get; set; }

	public Guid AttendanceQrSessionId { get; set; }

	public DateOnly AttendanceDate { get; set; }

	public DateTimeOffset CheckInAt { get; set; }

	public string Source { get; set; } = "qr";

	public Guid ClientRequestId { get; set; }

	public DateTimeOffset CreatedAt { get; set; }

	public DateTimeOffset? UpdatedAt { get; set; }

	public Tenant Tenant { get; set; } = null!;

	public User Staff { get; set; } = null!;

	public AttendanceQrSession AttendanceQrSession { get; set; } = null!;
}
