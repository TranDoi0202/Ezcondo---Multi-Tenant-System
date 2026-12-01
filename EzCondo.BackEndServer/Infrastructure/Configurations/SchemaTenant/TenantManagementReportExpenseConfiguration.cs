using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant;

internal sealed class TenantManagementReportExpenseConfiguration
	: IEntityTypeConfiguration<TenantManagementReportExpense>
{
	public void Configure(
		EntityTypeBuilder<TenantManagementReportExpense> builder)
	{
		builder.ToTable(
			"tenant_management_report_expenses",
			"tenant");

		builder.HasKey(x => x.Id);

		builder.Property(x => x.Category)
			.HasMaxLength(100)
			.IsRequired();

		builder.Property(x => x.Amount)
			.HasColumnType("numeric(18,2)")
			.IsRequired();

		builder.Property(x => x.OccurredOn)
			.HasColumnType("date")
			.IsRequired();

		builder.Property(x => x.Description)
			.HasMaxLength(1000);

		builder.Property(x => x.CreatedAt)
			.HasColumnType("timestamptz")
			.IsRequired();

		builder.ToTable(x =>
		{
			x.HasCheckConstraint("CK_tenant_management_report_expenses_amount_positive",
				"amount > 0");
		});

		builder.HasOne(x => x.Report)
			.WithMany(x => x.Expenses)
			.HasForeignKey(x => x.ReportId)
			.OnDelete(DeleteBehavior.Cascade);

		builder.HasOne<User>()
			.WithMany()
			.HasForeignKey(x => x.CreatedByManagerId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.HasIndex(x => new
		{
			x.TenantId,
			x.ReportId
		});
	}
}