namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant;

public sealed class TenantManagementReportExpense
{
	public Guid Id { get; set; }

	public Guid TenantId { get; set; }

	public Guid ReportId { get; set; }

	public string Category { get; set; } = null!;

	public decimal Amount { get; set; }

	public DateOnly OccurredOn { get; set; }

	public string? Description { get; set; }

	public Guid CreatedByManagerId { get; set; }

	public DateTimeOffset CreatedAt { get; set; }

	public TenantManagementReport Report { get; set; } = null!;
}