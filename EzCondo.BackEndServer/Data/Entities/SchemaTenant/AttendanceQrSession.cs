using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant;

/// <summary>
/// Một phiên QR được Quản lý tạo để nhân viên chấm công.
/// Payload gốc không được lưu; chỉ lưu hash để giảm rủi ro khi database bị lộ.
/// </summary>
public sealed class AttendanceQrSession : IAuditableEntity
{
	public Guid Id { get; set; }

	public Guid TenantId { get; set; }

	public Guid CreatedByManagerId { get; set; }

	public string TokenHash { get; set; } = string.Empty;

	public DateOnly BusinessDate { get; set; }

	public DateTimeOffset IssuedAt { get; set; }

	public DateTimeOffset ExpiresAt { get; set; }

	public DateTimeOffset CreatedAt { get; set; }

	public DateTimeOffset? UpdatedAt { get; set; }

	public Tenant Tenant { get; set; } = null!;
}
