using EzCondo.BackEndServer.Data.Entities;

namespace EzCondo.BackEndServer.Data.Entities.SchemaPlatform;

/// <summary>
/// Bản đọc (read model) hiện tại của Platform Dashboard.
/// PayloadJson chứa các chỉ số đã được worker tính toán; request của admin
/// chỉ đọc bản ghi này và không phải chạy lại các truy vấn tổng hợp.
/// </summary>
public sealed class PlatformDashboardSnapshot : IAuditableEntity
{
	public Guid Id { get; set; }

	public string SnapshotKey { get; set; } = "platform_home";

	public DateTimeOffset WindowStart { get; set; }

	public DateTimeOffset WindowEnd { get; set; }

	public DateTimeOffset DataThrough { get; set; }

	public string PayloadJson { get; set; } = "{}";

	public DateTimeOffset CreatedAt { get; set; }

	public DateTimeOffset? UpdatedAt { get; set; }
}
