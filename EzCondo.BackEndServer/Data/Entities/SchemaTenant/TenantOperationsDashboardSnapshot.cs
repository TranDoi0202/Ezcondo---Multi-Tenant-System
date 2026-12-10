using EzCondo.BackEndServer.Data.Entities;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant;

public sealed class TenantOperationsDashboardSnapshot : IAuditableEntity
{
	public Guid Id { get; set; }

	public Guid TenantId { get; set; }

	public string SnapshotKey { get; set; } = "operations_home";

	public int PeriodYear { get; set; }

	public int PeriodQuarter { get; set; }

	public DateOnly PeriodFrom { get; set; }

	public DateOnly PeriodTo { get; set; }

	public DateTimeOffset DataThrough { get; set; }

	public string PayloadJson { get; set; } = "{}";

	public DateTimeOffset CreatedAt { get; set; }

	public DateTimeOffset? UpdatedAt { get; set; }

	public Tenant Tenant { get; set; } = null!;
}