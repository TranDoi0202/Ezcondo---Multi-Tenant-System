using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaTenant
{
	internal sealed class PayrollConfiguration()
		: EntityConfigurationBase<Payroll>("payrolls", "tenant")
	{
		protected override void ConfigureEntity(EntityTypeBuilder<Payroll> b)
		{
			ConfigureUuidPrimaryKey(b);
			ConfigureCreatedAt(b);
			ConfigureUpdatedAt(b);
			ConfigureDeletedAt(b);
			ConfigureIsDeleted(b);

			b.Property(x => x.Title)
				.HasMaxLength(200)
				.IsRequired();

			b.Property(x => x.Netpay)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.DraftPublicationVersion)
				.HasDefaultValue(0)
				.IsRequired();

			b.Property(x => x.Status)
				.HasColumnType("tenant.payroll_status_enum")
				.IsRequired();

			b.Property(x => x.Version)
				.HasDefaultValue(1)
				.IsConcurrencyToken()
				.IsRequired();

			b.Property(x => x.PublishedAt)
				.HasColumnType("timestamptz");

			b.Property(x => x.PayrollMonth)
				.HasColumnType("date")
				.IsRequired();

			b.Property(x => x.PeriodFrom)
				.HasColumnType("date")
				.IsRequired();

			b.Property(x => x.PeriodTo)
				.HasColumnType("date")
				.IsRequired();

			b.Property(x => x.PaymentDate)
				.HasColumnType("date")
				.IsRequired();

			b.Property(x => x.TotalBaseSalary)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.SubmittedByManagerId);

			b.Property(x => x.SubmittedAt)
				.HasColumnType("timestamptz");

			b.Property(x => x.ApprovedByOwnerId);

			b.Property(x => x.ApprovedAt)
				.HasColumnType("timestamptz");

			b.HasOne<User>()
				.WithMany()
				.HasForeignKey(x => x.SubmittedByManagerId)
				.OnDelete(DeleteBehavior.NoAction);

			b.HasOne<User>()
				.WithMany()
				.HasForeignKey(x => x.ApprovedByOwnerId)
				.OnDelete(DeleteBehavior.NoAction);

			b.Property(x => x.TotalAdditionalWorkingDayAmount)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.TotalAllowance)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.TotalBonus)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.TotalDeduction)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.Property(x => x.TotalPenalty)
				.HasColumnType("numeric(18,2)")
				.IsRequired();

			b.HasOne(x => x.Tenant)
				.WithMany(x => x.Payrolls)
				.HasForeignKey(x => x.TenantId)
				.OnDelete(DeleteBehavior.Restrict);

			b.HasOne(x => x.ManagerCreated)
				.WithMany(x => x.Payrolls)
				.HasForeignKey(x => x.CreatedBy)
				.OnDelete(DeleteBehavior.NoAction);

			b.HasIndex(x => new
			{
				x.TenantId,
				x.PayrollMonth
			})
			.IsUnique()
			.HasFilter("\"is_deleted\" = false")
			.HasDatabaseName("ux_payrolls_tenant_payroll_month");

			b.ToTable(x =>
			{
				x.HasCheckConstraint(
					"ck_payrolls_netpay_non_negative",
					"netpay >= 0");

				x.HasCheckConstraint(
					"ck_payrolls_version",
					"version > 0");

				x.HasCheckConstraint(
					"ck_payrolls_draft_publication_version",
					"draft_publication_version >= 0");
			});

			b.HasAlternateKey(x => new { x.TenantId, x.Id });
		}
	}
}
