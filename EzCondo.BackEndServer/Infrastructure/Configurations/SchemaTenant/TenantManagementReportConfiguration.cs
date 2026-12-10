using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class TenantManagementReportConfiguration
	: IEntityTypeConfiguration<TenantManagementReport>
{
	public void Configure(
		EntityTypeBuilder<TenantManagementReport> builder)
	{
		builder.ToTable(
			"tenant_management_reports",
			"tenant");

		builder.HasKey(x => x.Id);

		builder.Property(x => x.Status)
			.HasColumnType(
				"tenant.tenant_management_report_status_enum")
			.IsRequired();

		builder.Property(x => x.PeriodFrom)
			.HasColumnType("date")
			.IsRequired();

		builder.Property(x => x.PeriodTo)
			.HasColumnType("date")
			.IsRequired();

		builder.Property(x => x.AsOf)
			.HasColumnType("timestamptz")
			.IsRequired();

		builder.Property(x => x.BilledAmount)
			.HasColumnType("numeric(18,2)");

		builder.Property(x => x.CollectedAmount)
			.HasColumnType("numeric(18,2)");

		builder.Property(x => x.OutstandingAmount)
			.HasColumnType("numeric(18,2)");

		builder.Property(x => x.PayrollExpenseAmount)
			.HasColumnType("numeric(18,2)");

		builder.Property(x => x.ManualExpenseAmount)
			.HasColumnType("numeric(18,2)");

		builder.Property(x => x.ProfitAmount)
			.HasColumnType("numeric(18,2)");

		builder.Property(x => x.MissingDataNote)
			.HasMaxLength(2000);

		builder.Property(x => x.ManagerNote)
			.HasMaxLength(2000);

		builder.Property(x => x.UpdatedAt)
			.HasColumnType("timestamptz")
			.IsConcurrencyToken();

		builder.Property(x => x.ApprovedAt)
			.HasColumnType("timestamptz");

		builder.HasOne(x => x.ApprovedByOwner)
			.WithMany()
			.HasForeignKey(x => x.ApprovedByOwnerId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.HasIndex(x => new
		{
			x.TenantId,
			x.Year,
			x.Quarter
		}).IsUnique();

		builder.HasOne(x => x.Tenant)
			.WithMany()
			.HasForeignKey(x => x.TenantId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.HasOne(x => x.CreatedByManager)
			.WithMany()
			.HasForeignKey(x => x.CreatedByManagerId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.HasOne(x => x.UpdatedByManager)
			.WithMany()
			.HasForeignKey(x => x.UpdatedByManagerId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.HasOne(x => x.SubmittedByManager)
			.WithMany()
			.HasForeignKey(x => x.SubmittedByManagerId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.ToTable(x =>
		{
			x.HasCheckConstraint(
				"CK_tenant_management_reports_quarter",
				"quarter >= 1 AND quarter <= 4");

			x.HasCheckConstraint(
				"CK_tenant_management_reports_year",
				"year >= 2000 AND year <= 2100");
		});
	}
}