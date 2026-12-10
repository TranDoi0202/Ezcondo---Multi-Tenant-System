using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant
{
	internal sealed class PayrollDetailConfiguration()
		: EntityConfigurationBase<PayrollDetail>("payroll_details", "tenant")
	{
		protected override void ConfigureEntity(EntityTypeBuilder<PayrollDetail> b)
		{
			ConfigureUuidPrimaryKey(b);

			b.Property(x => x.BaseSalary)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.Allowance)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.Deduction)
				.HasColumnType("numeric(18,2)")
				.IsRequired();
			
			b.Property(x => x.AdditionalWorkingDayAmount)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.StaffFullNameSnapshot)
				.HasMaxLength(200)
				.IsRequired();

			b.Property(x => x.StaffEmailSnapshot)
				.HasMaxLength(256)
				.IsRequired();

			b.Property(x => x.BonusAmount)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.PenaltyAmount)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.NetAmount)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.StandardWorkingDay)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.PaidLeaveDay)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.UnpaidLeaveDay)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.Status)
				.HasColumnType("tenant.payroll_detail_status_enum")
				.HasDefaultValueSql("'draft'::tenant.payroll_detail_status_enum")
				.HasSentinel(PayrollDetailStatusEnum.Draft)
				.IsRequired();

			b.Property(x => x.ManagerNote)
				.HasColumnType("text");

			b.Property(x => x.EmployeeNote)
				.HasColumnType("text");

			b.Property(x => x.EmployeeConfirmedAt)
				.HasColumnType("timestamptz");

			b.Property(x => x.StandardDailySalary)
				.HasColumnType("numeric(18,2)")
				.IsRequired();
			
			b.Property(x => x.UnpaidLeaveDeduction)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.OvertimeWeekendDays)
				.HasColumnType("numeric(8,2)")
				.IsRequired();

			b.Property(x => x.OvertimeHolidayDays)
				.HasColumnType("numeric(8,2)")
				.IsRequired();

			b.ToTable(x =>
			{
				x.HasCheckConstraint(
					"ck_payroll_details_unpaid_leave_deduction_non_negative",
					"unpaid_leave_deduction >= 0");

				x.HasCheckConstraint(
					"ck_payroll_details_base_salary_non_negative",
					"base_salary >= 0");

				x.HasCheckConstraint(
					"ck_payroll_details_allowance_non_negative",
					"allowance >= 0");

				x.HasCheckConstraint(
					"ck_payroll_details_deduction_non_negative",
					"deduction >= 0");

				x.HasCheckConstraint(
					"ck_payroll_details_bonus_non_negative",
					"bonus_amount >= 0");

				x.HasCheckConstraint(
					"ck_payroll_details_penalty_non_negative",
					"penalty_amount >= 0");

				x.HasCheckConstraint(
					"ck_payroll_details_net_amount_non_negative",
					"net_amount >= 0");

				x.HasCheckConstraint(
					"ck_payroll_details_overtime_weekend_days_non_negative",
					"overtime_weekend_days >= 0");

				x.HasCheckConstraint(
					"ck_payroll_details_overtime_holiday_days_non_negative",
					"overtime_holiday_days >= 0");

				x.HasCheckConstraint(
					"ck_payroll_details_additional_working_day_amount_non_negative",
					"additional_working_day_amount >= 0");
			});

			b.HasOne(x => x.Tenant)
				.WithMany(x => x.PayrollDetails)
				.HasForeignKey(x => x.TenantId)
				.OnDelete(DeleteBehavior.Restrict);

			b.HasOne(x => x.Staff)
				.WithMany(x => x.PayrollDetails)
				.HasForeignKey(x => x.StaffReceive)
				.OnDelete(DeleteBehavior.NoAction);

			b.HasOne(x => x.Payroll)
				.WithMany(x => x.PayrollDetails)
				.HasForeignKey(x => new { x.TenantId, x.PayrollId })
				.HasPrincipalKey(x => new { x.TenantId, x.Id })
				.OnDelete(DeleteBehavior.NoAction);

			b.HasAlternateKey(x => new { x.TenantId, x.Id });

			b.HasIndex(x => new { x.TenantId, x.PayrollId, x.StaffReceive }).IsUnique();
		}
	}
}
