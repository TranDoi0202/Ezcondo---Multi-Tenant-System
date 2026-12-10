using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzCondo.BackEndServer.Infrastructure.Configurations.SchemaIdentity
{
	internal sealed class UserConfiguration()
		: EntityConfigurationBase<User>("users", "identity")
	{
		protected override void ConfigureEntity(EntityTypeBuilder<User> b)
		{
			ConfigureUuidPrimaryKey(b);
			ConfigureCreatedAt(b);
			ConfigureUpdatedAt(b);
			ConfigureDeletedAt(b);
			ConfigureIsDeleted(b);

			b.Property(x => x.FullName).HasMaxLength(200).IsRequired();
			b.Property(x => x.AvatarUrl).HasColumnType("text");
			b.Property(x => x.Status).HasColumnType("identity.user_status_enum").IsRequired();
			b.Property(x => x.CitizenId).HasMaxLength(50);
			b.Property(x => x.EmployeementContract).HasColumnType("text");
			b.Property(x => x.DateOfBirth).HasColumnType("date");
			b.Property(x => x.BankName).HasMaxLength(100);
			b.Property(x => x.BankAccountNumber).HasMaxLength(50);

			b.Property(x => x.HouseholdMemberCount)
				.HasColumnType("integer");

			b.ToTable(x =>
			{
				x.HasCheckConstraint(
					"CK_users_household_member_count_positive",
					"household_member_count IS NULL " +
					"OR household_member_count >= 1");
			});

			b.Property(x => x.StaffStatus)
				.HasColumnType("identity.staff_status_enum");

			b.Property(x => x.FirstPasswordSetAt)
				.HasColumnType("timestamptz");

			b.Property(x => x.MonthlyBaseSalary)
				.HasColumnType("numeric(18,2)");

			b.Property(x => x.StandardWorkingDays)
				.HasColumnType("integer");

			b.Property(x => x.StandardDailySalary)
				.HasColumnType("numeric(18,2)");

			b.HasOne(x => x.Tenant)
				.WithMany(x => x.Users)
				.HasForeignKey(x => x.TenantId)
				.OnDelete(DeleteBehavior.Restrict);
				
			b.ToTable(x =>
			{
				x.HasCheckConstraint(
					"CK_users_tenant_email_not_blank",
					"tenant_id IS NULL " +
					"OR (email IS NOT NULL AND btrim(email) <> '')");

				x.HasCheckConstraint(
					"CK_users_is_deleted_and_deleted_at",
					"(is_deleted = false AND deleted_at IS NULL) " +
					"OR (is_deleted = true AND deleted_at IS NOT NULL)");

				x.HasCheckConstraint(
					"CK_users_bank_name_and_bank_account_name",
					"(bank_name IS NULL AND bank_account_number IS NULL) " +
					"OR (bank_name IS NOT NULL AND bank_account_number IS NOT NULL)");

				x.HasCheckConstraint(
					"CK_users_inviting_staff_status_null",
					"(status <> 'inviting'::identity.user_status_enum) " +
					"OR (staff_status IS NULL)");

				x.HasCheckConstraint(
					"CK_users_salary_fields_consistent",
					"""
					(
						monthly_base_salary IS NULL
						AND standard_working_days IS NULL
						AND standard_daily_salary IS NULL
					)
					OR
					(
						monthly_base_salary > 0
						AND standard_working_days = 26
						AND standard_daily_salary =
							round(monthly_base_salary / 26::numeric, 2)
					)
					""");
			});

			b.HasIndex(x => x.NormalizedEmail)
				.HasDatabaseName("ux_users_platform_normalized_email")
				.IsUnique()
				.HasFilter(
					"tenant_id IS NULL AND normalized_email IS NOT NULL");

			b.HasIndex(x => new
			{
				x.TenantId,
				x.NormalizedEmail
			})
			.HasDatabaseName("ux_users_tenant_normalized_email")
			.IsUnique()
			.HasFilter(
				"tenant_id IS NOT NULL AND normalized_email IS NOT NULL");

			b.HasIndex(x => new
			{
				x.TenantId,
				x.Status,
				x.StaffStatus
			})
			.HasDatabaseName("ix_users_tenant_staff_status")
			.HasFilter("tenant_id IS NOT NULL");

			b.HasIndex(x => x.PhoneNumber)
				.HasDatabaseName("ux_users_phone")
				.IsUnique()
				.HasFilter("phone_number IS NOT NULL");

			b.HasIndex(x => x.TenantId)
				.HasDatabaseName("ix_users_tenant")
				.HasFilter("tenant_id IS NOT NULL");
		}
	}
}
