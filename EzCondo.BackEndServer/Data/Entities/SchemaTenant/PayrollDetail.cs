using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant;

public class PayrollDetail
{
	public Guid Id { get; set; }

	public Guid TenantId { get; set; }

	public Guid PayrollId { get; set; }

	public Guid StaffReceive { get; set; }

	public string StaffFullNameSnapshot { get; set; }
		= string.Empty;

	public string StaffEmailSnapshot { get; set; }
		= string.Empty;

	public decimal BaseSalary { get; set; }

	public decimal Allowance { get; set; }

	public decimal Deduction { get; set; }

	public decimal BonusAmount { get; set; }

	public decimal PenaltyAmount { get; set; }

	public decimal NetAmount { get; set; }

	public decimal StandardWorkingDay { get; set; }

	public decimal PaidLeaveDay { get; set; }

	public decimal UnpaidLeaveDay { get; set; }

	public decimal OvertimeWeekendDays { get; set; }

	public decimal OvertimeHolidayDays { get; set; }

	public decimal StandardDailySalary { get; set; }

	public decimal AdditionalWorkingDayAmount { get; set; }

	public decimal UnpaidLeaveDeduction { get; set; }

	public PayrollDetailStatusEnum Status { get; set; }
		= PayrollDetailStatusEnum.Draft;

	public string? ManagerNote { get; set; }

	public string? EmployeeNote { get; set; }

	public Tenant Tenant { get; set; } = null!;

	public User Staff { get; set; } = null!;

	public Payroll Payroll { get; set; } = null!;

	public ICollection<PayrollDisbursementItem>
		PayrollDisbursementItems
	{ get; set; }
		= new List<PayrollDisbursementItem>();
}