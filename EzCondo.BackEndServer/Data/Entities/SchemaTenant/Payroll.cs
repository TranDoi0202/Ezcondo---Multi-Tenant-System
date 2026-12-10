using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant;

public class Payroll : ISoftDeletableEntity, IAuditableEntity
{
	public Guid Id { get; set; }

	public Guid TenantId { get; set; }

	public Guid CreatedBy { get; set; }

	public string Title { get; set; } = string.Empty;

	public PayrollStatusEnum Status { get; set; }
		= PayrollStatusEnum.Draft;

	public int Version { get; set; } = 1;

	public Guid? SubmittedByManagerId { get; set; }

	public DateTimeOffset? SubmittedAt { get; set; }

	public Guid? ApprovedByOwnerId { get; set; }

	public DateTimeOffset? ApprovedAt { get; set; }

	public int DraftPublicationVersion { get; set; }

	public DateOnly PayrollMonth { get; set; }

	public DateOnly PeriodFrom { get; set; }

	public DateOnly PeriodTo { get; set; }

	public DateOnly PaymentDate { get; set; }

	public decimal TotalBaseSalary { get; set; }

	public decimal TotalAllowance { get; set; }

	public decimal TotalBonus { get; set; }

	public decimal TotalDeduction { get; set; }

	public decimal TotalPenalty { get; set; }

	// Tổng tiền thực nhận của cả kỳ lương
	public decimal Netpay { get; set; }

	public decimal TotalAdditionalWorkingDayAmount { get; set; }

	public DateTimeOffset? PublishedAt { get; set; }

	public bool IsDeleted { get; set; }

	public DateTimeOffset? DeletedAt { get; set; }

	public DateTimeOffset CreatedAt { get; set; }

	public DateTimeOffset? UpdatedAt { get; set; }

	public Tenant Tenant { get; set; } = null!;

	public User ManagerCreated { get; set; } = null!;

	public ICollection<PayrollDetail> PayrollDetails { get; set; }
		= new List<PayrollDetail>();

}
