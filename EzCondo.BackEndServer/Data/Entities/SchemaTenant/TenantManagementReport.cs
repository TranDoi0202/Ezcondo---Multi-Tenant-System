using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant;

public sealed class TenantManagementReport
{
	public Guid Id { get; set; }

	public Guid TenantId { get; set; }

	public int Year { get; set; }

	public int Quarter { get; set; }

	public DateOnly PeriodFrom { get; set; }

	public DateOnly PeriodTo { get; set; }

	public DateTimeOffset AsOf { get; set; }
	public Guid? ApprovedByOwnerId { get; set; }

	public DateTimeOffset? ApprovedAt { get; set; }

	public User? ApprovedByOwner { get; set; }

	public TenantManagementReportStatusEnum Status { get; set; }
		= TenantManagementReportStatusEnum.Draft;

	// Nhân sự
	public int WorkingStaffCount { get; set; }

	public int ManagerCount { get; set; }

	public int StaffCount { get; set; }

	public int NewlyActivatedStaffCount { get; set; }

	public int? ResignedStaffCount { get; set; }

	public int? ManualResignedStaffCount { get; set; }

	public int UnknownEmploymentDateCount { get; set; }

	// Tài chính
	public decimal? BilledAmount { get; set; }

	public decimal? CollectedAmount { get; set; }

	public decimal? OutstandingAmount { get; set; }

	public decimal? PayrollExpenseAmount { get; set; }

	public decimal? ManualExpenseAmount { get; set; }

	public decimal? ProfitAmount { get; set; }

	public bool IsFinanceDataComplete { get; set; }

	// Nhân khẩu
	public int ActiveResidentAccountCount { get; set; }

	public int ActiveResidentContractCount { get; set; }

	public int OccupiedApartmentCount { get; set; }

	public int? ActualResidentCount { get; set; }

	public int? ManualActualResidentCount { get; set; }

	public int NewResidentAccountCount { get; set; }

	public int NewContractCount { get; set; }

	public int EndedContractCount { get; set; }

	public int PopulationHistoryChangeCount { get; set; }

	public bool IsPopulationDataComplete { get; set; }

	public string? MissingDataNote { get; set; }

	public string? ManagerNote { get; set; }

	public Guid CreatedByManagerId { get; set; }

	public DateTimeOffset CreatedAt { get; set; }

	public Guid? UpdatedByManagerId { get; set; }

	public DateTimeOffset? UpdatedAt { get; set; }

	public Guid? SubmittedByManagerId { get; set; }

	public DateTimeOffset? SubmittedAt { get; set; }

	public Tenant Tenant { get; set; } = null!;

	public User CreatedByManager { get; set; } = null!;

	public User? UpdatedByManager { get; set; }

	public User? SubmittedByManager { get; set; }

	public ICollection<TenantManagementReportExpense> Expenses { get; set; }
		= new List<TenantManagementReportExpense>();
}