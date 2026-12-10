using EzCondo.BackEndServer.Data.Entities;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaNotification;
using EzCondo.BackEndServer.Data.Entities.SchemaPayment;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Entities.SchemaSecurity;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using IdentityUser = Microsoft.AspNetCore.Identity.IdentityUser;

namespace EzCondo.BackEndServer.Data
{
	public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityUserContext<User, Guid>(options)
	{
		public DbSet<Contract> Contracts => Set<Contract>();
		public DbSet<Notification> Notifications => Set<Notification>();
		public DbSet<ApartmentEditHistory> ApartmentEditHistories => Set<ApartmentEditHistory>();
		public DbSet<ProviderAccount> ProviderAccounts => Set<ProviderAccount>();
		public DbSet<SubscriptionPaymentAllocation> SubscriptionPaymentAllocations => Set<SubscriptionPaymentAllocation>();
		public DbSet<PaymentRequest> PaymentRequests => Set<PaymentRequest>();
		public DbSet<TenantOperationsDashboardSnapshot> TenantOperationsDashboardSnapshots => Set<TenantOperationsDashboardSnapshot>();
		public DbSet<SubscriptionPaymentAttempt> SubscriptionPaymentAttempts => Set<SubscriptionPaymentAttempt>();
		public DbSet<Rule> Rules => Set<Rule>();
		public DbSet<Complaint> Complaints => Set<Complaint>();
		public DbSet<Subscription> Subscriptions => Set<Subscription>();
		public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
		public DbSet<Tenant> Tenants => Set<Tenant>();
		public DbSet<Apartment> Apartments => Set<Apartment>();
		public DbSet<Invitation> Invitations => Set<Invitation>();
		public DbSet<SubscriptionInvoice> SubscriptionInvoices => Set<SubscriptionInvoice>();
		public DbSet<SubscriptionRenewalRequest> SubscriptionRenewalRequests => Set<SubscriptionRenewalRequest>();
		public DbSet<Invoice> Invoices => Set<Invoice>();
		public DbSet<InvoiceDetail> InvoiceDetails => Set<InvoiceDetail>();
		public DbSet<InvoiceEditHistory> InvoiceEditHistories => Set<InvoiceEditHistory>();
		public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
		public DbSet<PaymentWebhookEvent> PaymentWebhookEvents => Set<PaymentWebhookEvent>();
		public DbSet<Payroll> Payrolls => Set<Payroll>();
		public DbSet<PayrollDetail> PayrollDetails => Set<PayrollDetail>();
		public DbSet<Permission> Permissions => Set<Permission>();
		public DbSet<Role> Roles => Set<Role>();
		public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
		public DbSet<UserRole> UserRoles => Set<UserRole>();
		public DbSet<Service> Services => Set<Service>();
		public DbSet<ApartmentUtilityReading> ApartmentUtilityReadings => Set<ApartmentUtilityReading>();
		public DbSet<ApartmentVehicleRegistration> ApartmentVehicleRegistrations => Set<ApartmentVehicleRegistration>();
		public DbSet<StaffTimeSheet> StaffTimeSheets => Set<StaffTimeSheet>();
		public DbSet<AttendanceQrSession> AttendanceQrSessions => Set<AttendanceQrSession>();
		public DbSet<StaffAttendanceRecord> StaffAttendanceRecords => Set<StaffAttendanceRecord>();
		public DbSet<TenantManagementReport> TenantManagementReports => Set<TenantManagementReport>();
		public DbSet<InvoicePaymentAttempt> InvoicePaymentAttempts => Set<InvoicePaymentAttempt>();
		public DbSet<InvoicePaymentAllocation> InvoicePaymentAllocations => Set<InvoicePaymentAllocation>();

		public DbSet<TenantManagementReportExpense> TenantManagementReportExpenses => Set<TenantManagementReportExpense>();

		public DbSet<ApartmentPopulationHistory> ApartmentPopulationHistories => Set<ApartmentPopulationHistory>();
		public DbSet<PlatformDashboardSnapshot> PlatformDashboardSnapshots => Set<PlatformDashboardSnapshot>();
		public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
		public DbSet<PasswordChangeChallenge> PasswordChangeChallenges => Set<PasswordChangeChallenge>();

		protected override void OnModelCreating(ModelBuilder b)
		{
			base.OnModelCreating(b);

			b.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims", "identity");
			b.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins", "identity");
			b.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens", "identity");

			b.HasPostgresExtension("citext");

			b.HasPostgresEnum<SubscriptionInvoiceStatus>(schema: "platform", name: "subscription_invoice_status");
			b.HasPostgresEnum<SubscriptionRenewalRequestStatus>(schema: "platform", name: "subscription_renewal_request_status");
			b.HasPostgresEnum<SubscriptionPaymentAttemptStatus>(schema: "platform", name: "subscription_payment_attempt_status");
			b.HasPostgresEnum<SubscriptionStatusEnum>(schema: "platform", name: "subscription_status_enum");
			b.HasPostgresEnum<TenantStatusEnum>(schema: "platform", name: "tenant_status_enum");
			b.HasPostgresEnum<RoleScopeEnum>(schema: "security", name: "role_scope_enum");
			b.HasPostgresEnum<UserStatusEnum>(schema: "identity", name: "user_status_enum");
			b.HasPostgresEnum<InvoicePaymentAttemptStatus>(schema: "tenant", name: "invoice_payment_attempt_status");
			b.HasPostgresEnum<InvitationStatusEnum>(schema: "tenant", name: "invitation_status_enum");
			b.HasPostgresEnum<PayrollStatusEnum>(schema: "tenant", name: "payroll_status_enum");
			b.HasPostgresEnum<TenantInvoiceStatus>(schema: "tenant", name: "tenant_invoice_status");
			b.HasPostgresEnum<UtilityTypeEnum>(schema: "tenant", name: "utility_type_enum");
			b.HasPostgresEnum<VehicleTypeEnum>(schema: "tenant", name: "vehicle_type_enum");
			b.HasPostgresEnum<PaymentRequestStatus>(schema: "payment", name: "payment_request_status");
			b.HasPostgresEnum<PaymentTransactionStatus>(schema: "payment", name: "payment_transaction_status");
			b.HasPostgresEnum<ProcessingStatusEnum>(schema: "payment", name: "processing_status_enum");
			b.HasPostgresEnum<ProviderOwnerScope>(schema: "payment", name: "provider_owner_scope");
			b.HasPostgresEnum<ApartmentOccupancyStatusEnum>(schema: "tenant", name: "apartment_occupancy_status_enum");
			b.HasPostgresEnum<ComplaintStatusEnum>(schema: "tenant", name: "complaint_status_enum");
			b.HasPostgresEnum<StaffStatusEnum>(schema: "identity", name: "staff_status_enum");
			b.HasPostgresEnum<PayrollDetailStatusEnum>(schema: "tenant", name: "payroll_detail_status_enum");
			b.HasPostgresEnum<ServiceKindEnum>(schema: "tenant", name: "service_kind_enum");
			b.HasPostgresEnum<ServiceStatusEnum>(schema: "tenant", name: "service_status_enum");
			b.HasPostgresEnum<TenantManagementReportStatusEnum>(schema: "tenant", name: "tenant_management_report_status_enum");

			b.HasSequence<long>(
					"subscription_invoice_no_seq",
					"platform")
				.StartsAt(1)
				.IncrementsBy(1);

			b.HasSequence<long>(
				"payment_order_code_seq",
				"payment")
			.StartsAt(1)
			.IncrementsBy(1);

			b.HasDefaultSchema("public");

			b.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
		}

		public override int SaveChanges(bool acceptAllChangesOnSuccess)
		{
			ApplyAuditValues();
			return base.SaveChanges(acceptAllChangesOnSuccess);
		}

		public override Task<int> SaveChangesAsync(
			bool acceptAllChangesOnSuccess,
			CancellationToken cancellationToken = default)
		{
			ApplyAuditValues();
			return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
		}

		private void ApplyAuditValues()
		{
			var now = DateTimeOffset.UtcNow;

			foreach(var entry in ChangeTracker.Entries<IAuditableEntity>())
			{
				if(entry.State == EntityState.Added && entry.Entity.CreatedAt == default)
				{
					entry.Entity.CreatedAt = now;
				}

				if(entry.State == EntityState.Modified)
				{
					entry.Entity.UpdatedAt = now;
				}
			}

			foreach(var entry in ChangeTracker.Entries<ISoftDeletableEntity>())
			{
				if(entry.State is EntityState.Added or EntityState.Modified)
				{
					entry.Entity.DeletedAt = entry.Entity.IsDeleted
						? entry.Entity.DeletedAt ?? now
						: null;
				}
			}
		}
	}
}
