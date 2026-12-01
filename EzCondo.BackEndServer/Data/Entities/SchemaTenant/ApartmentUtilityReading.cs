using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant;

public sealed class ApartmentUtilityReading
	: IAuditableEntity
{
	public Guid Id { get; set; }

	public Guid TenantId { get; set; }

	public Guid ApartmentId { get; set; }

	public UtilityTypeEnum UtilityType { get; set; }

	// Luôn lưu ngày đầu tháng, ví dụ 2026-11-01.
	public DateOnly BillingPeriod { get; set; }

	public decimal PreviousReading { get; set; }

	public decimal CurrentReading { get; set; }

	public Guid RecordedByStaff { get; set; }

	public string Source { get; set; } = "manual";

	public DateTimeOffset CreatedAt { get; set; }

	public DateTimeOffset? UpdatedAt { get; set; }

	public Tenant Tenant { get; set; } = null!;

	public Apartment Apartment { get; set; } = null!;
}