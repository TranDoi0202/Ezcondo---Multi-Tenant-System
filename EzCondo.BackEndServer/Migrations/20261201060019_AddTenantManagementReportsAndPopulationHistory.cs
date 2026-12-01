using System;
using EzCondo.BackEndServer.Data.Enums;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantManagementReportsAndPopulationHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:identity.staff_status_enum", "working,resigned")
                .Annotation("Npgsql:Enum:identity.user_status_enum", "active,locked,inviting")
                .Annotation("Npgsql:Enum:payment.payment_request_status", "pending,underpaid,paid,cancelled,expired,failed")
                .Annotation("Npgsql:Enum:payment.payment_transaction_status", "received,verified,rejected")
                .Annotation("Npgsql:Enum:payment.payout_batch_status", "created,submitting,processing,partially_succeeded,succeeded,failed,cancelled")
                .Annotation("Npgsql:Enum:payment.payout_item_status_enum", "created,processing,succeeded,failed,cancelled")
                .Annotation("Npgsql:Enum:payment.processing_status_enum", "received,processing,succeeded,failed")
                .Annotation("Npgsql:Enum:payment.provider_owner_scope", "platform,tenant")
                .Annotation("Npgsql:Enum:platform.subscription_invoice_status", "draft,issued,partially_paid,paid,overdue,cancelled")
                .Annotation("Npgsql:Enum:platform.subscription_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .Annotation("Npgsql:Enum:platform.subscription_renewal_request_status", "awaiting_tenant_decision,tenant_declined,awaiting_platform_review,invoice_draft_created,invoice_issued,paid_awaiting_activation,activated,expired")
                .Annotation("Npgsql:Enum:platform.subscription_status_enum", "trial,active,past_due,cancelled,expired")
                .Annotation("Npgsql:Enum:platform.tenant_status_enum", "trial,active,suspended,expired,closed")
                .Annotation("Npgsql:Enum:security.role_scope_enum", "platform,tenant")
                .Annotation("Npgsql:Enum:tenant.apartment_occupancy_status_enum", "available,occupied,maintenance")
                .Annotation("Npgsql:Enum:tenant.complaint_status_enum", "submitted,acknowledged,rejected,resolved")
                .Annotation("Npgsql:Enum:tenant.invitation_status_enum", "accepted,sent,revoked,expired,pending_delivery")
                .Annotation("Npgsql:Enum:tenant.invoice_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_detail_status_enum", "draft,employee_review,employee_confirmed,needs_manager_revision,submitted_for_owner_approval,approved,rejected")
                .Annotation("Npgsql:Enum:tenant.payroll_disbursement_item_status", "ready,processing,succeeded,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_disbursement_status", "ready,issuing,processing,partially_succeeded,succeeded,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
                .Annotation("Npgsql:Enum:tenant.service_kind_enum", "fixed_charge,optional_facility")
                .Annotation("Npgsql:Enum:tenant.service_status_enum", "active,inactive")
                .Annotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .Annotation("Npgsql:Enum:tenant.tenant_management_report_status_enum", "draft,submitted")
                .Annotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .Annotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:Enum:identity.staff_status_enum", "working,resigned")
                .OldAnnotation("Npgsql:Enum:identity.user_status_enum", "active,locked,inviting")
                .OldAnnotation("Npgsql:Enum:payment.payment_request_status", "pending,underpaid,paid,cancelled,expired,failed")
                .OldAnnotation("Npgsql:Enum:payment.payment_transaction_status", "received,verified,rejected")
                .OldAnnotation("Npgsql:Enum:payment.payout_batch_status", "created,submitting,processing,partially_succeeded,succeeded,failed,cancelled")
                .OldAnnotation("Npgsql:Enum:payment.payout_item_status_enum", "created,processing,succeeded,failed,cancelled")
                .OldAnnotation("Npgsql:Enum:payment.processing_status_enum", "received,processing,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:payment.provider_owner_scope", "platform,tenant")
                .OldAnnotation("Npgsql:Enum:platform.subscription_invoice_status", "draft,issued,partially_paid,paid,overdue,cancelled")
                .OldAnnotation("Npgsql:Enum:platform.subscription_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .OldAnnotation("Npgsql:Enum:platform.subscription_renewal_request_status", "awaiting_tenant_decision,tenant_declined,awaiting_platform_review,invoice_draft_created,invoice_issued,paid_awaiting_activation,activated,expired")
                .OldAnnotation("Npgsql:Enum:platform.subscription_status_enum", "trial,active,past_due,cancelled,expired")
                .OldAnnotation("Npgsql:Enum:platform.tenant_status_enum", "trial,active,suspended,expired,closed")
                .OldAnnotation("Npgsql:Enum:security.role_scope_enum", "platform,tenant")
                .OldAnnotation("Npgsql:Enum:tenant.apartment_occupancy_status_enum", "available,occupied,maintenance")
                .OldAnnotation("Npgsql:Enum:tenant.complaint_status_enum", "submitted,acknowledged,rejected,resolved")
                .OldAnnotation("Npgsql:Enum:tenant.invitation_status_enum", "accepted,sent,revoked,expired,pending_delivery")
                .OldAnnotation("Npgsql:Enum:tenant.invoice_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_detail_status_enum", "draft,employee_review,employee_confirmed,needs_manager_revision,submitted_for_owner_approval,approved,rejected")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_disbursement_item_status", "ready,processing,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_disbursement_status", "ready,issuing,processing,partially_succeeded,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
                .OldAnnotation("Npgsql:Enum:tenant.service_kind_enum", "fixed_charge,optional_facility")
                .OldAnnotation("Npgsql:Enum:tenant.service_status_enum", "active,inactive")
                .OldAnnotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .OldAnnotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .OldAnnotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.AddColumn<int>(
                name: "household_member_count",
                schema: "identity",
                table: "users",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "apartment_population_histories",
                schema: "tenant",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApartmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    PopulationCount = table.Column<int>(type: "integer", nullable: false),
                    PreviousPopulationCount = table.Column<int>(type: "integer", nullable: true),
                    EffectiveAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_apartment_population_histories", x => x.Id);
                    table.CheckConstraint("CK_apartment_population_history_population_nonnegative", "\"PopulationCount\" >= 0");
                    table.CheckConstraint("CK_apartment_population_history_previous_nonnegative", "\"PreviousPopulationCount\" IS NULL OR \"PreviousPopulationCount\" >= 0");
                    table.ForeignKey(
                        name: "FK_apartment_population_histories_apartments_ApartmentId",
                        column: x => x.ApartmentId,
                        principalSchema: "tenant",
                        principalTable: "apartments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_apartment_population_histories_tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_apartment_population_histories_users_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tenant_management_reports",
                schema: "tenant",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Quarter = table.Column<int>(type: "integer", nullable: false),
                    PeriodFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodTo = table.Column<DateOnly>(type: "date", nullable: false),
                    AsOf = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    Status = table.Column<TenantManagementReportStatusEnum>(type: "tenant.tenant_management_report_status_enum", nullable: false),
                    WorkingStaffCount = table.Column<int>(type: "integer", nullable: false),
                    ManagerCount = table.Column<int>(type: "integer", nullable: false),
                    StaffCount = table.Column<int>(type: "integer", nullable: false),
                    NewlyActivatedStaffCount = table.Column<int>(type: "integer", nullable: false),
                    ResignedStaffCount = table.Column<int>(type: "integer", nullable: true),
                    ManualResignedStaffCount = table.Column<int>(type: "integer", nullable: true),
                    UnknownEmploymentDateCount = table.Column<int>(type: "integer", nullable: false),
                    BilledAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    CollectedAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    OutstandingAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    PayrollExpenseAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    ManualExpenseAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    ProfitAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    IsFinanceDataComplete = table.Column<bool>(type: "boolean", nullable: false),
                    ActiveResidentAccountCount = table.Column<int>(type: "integer", nullable: false),
                    ActiveResidentContractCount = table.Column<int>(type: "integer", nullable: false),
                    OccupiedApartmentCount = table.Column<int>(type: "integer", nullable: false),
                    ActualResidentCount = table.Column<int>(type: "integer", nullable: true),
                    ManualActualResidentCount = table.Column<int>(type: "integer", nullable: true),
                    NewResidentAccountCount = table.Column<int>(type: "integer", nullable: false),
                    NewContractCount = table.Column<int>(type: "integer", nullable: false),
                    EndedContractCount = table.Column<int>(type: "integer", nullable: false),
                    PopulationHistoryChangeCount = table.Column<int>(type: "integer", nullable: false),
                    IsPopulationDataComplete = table.Column<bool>(type: "boolean", nullable: false),
                    MissingDataNote = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ManagerNote = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedByManagerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedByManagerId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    SubmittedByManagerId = table.Column<Guid>(type: "uuid", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_management_reports", x => x.Id);
                    table.CheckConstraint("CK_tenant_management_reports_quarter", "\"Quarter\" >= 1 AND \"Quarter\" <= 4");
                    table.CheckConstraint("CK_tenant_management_reports_year", "\"Year\" >= 2000 AND \"Year\" <= 2100");
                    table.ForeignKey(
                        name: "FK_tenant_management_reports_tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "platform",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tenant_management_reports_users_CreatedByManagerId",
                        column: x => x.CreatedByManagerId,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tenant_management_reports_users_SubmittedByManagerId",
                        column: x => x.SubmittedByManagerId,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tenant_management_reports_users_UpdatedByManagerId",
                        column: x => x.UpdatedByManagerId,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tenant_management_report_expenses",
                schema: "tenant",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReportId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    OccurredOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedByManagerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_management_report_expenses", x => x.Id);
                    table.CheckConstraint("CK_tenant_management_report_expenses_amount_positive", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_tenant_management_report_expenses_tenant_management_reports~",
                        column: x => x.ReportId,
                        principalSchema: "tenant",
                        principalTable: "tenant_management_reports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tenant_management_report_expenses_users_CreatedByManagerId",
                        column: x => x.CreatedByManagerId,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_users_household_member_count_positive",
                schema: "identity",
                table: "users",
                sql: "household_member_count IS NULL OR household_member_count >= 1");

            migrationBuilder.CreateIndex(
                name: "IX_apartment_population_histories_ApartmentId",
                schema: "tenant",
                table: "apartment_population_histories",
                column: "ApartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_apartment_population_histories_RecordedByUserId",
                schema: "tenant",
                table: "apartment_population_histories",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_apartment_population_histories_TenantId_ApartmentId_Effecti~",
                schema: "tenant",
                table: "apartment_population_histories",
                columns: new[] { "TenantId", "ApartmentId", "EffectiveAt" });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_management_report_expenses_CreatedByManagerId",
                schema: "tenant",
                table: "tenant_management_report_expenses",
                column: "CreatedByManagerId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_management_report_expenses_ReportId",
                schema: "tenant",
                table: "tenant_management_report_expenses",
                column: "ReportId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_management_report_expenses_TenantId_ReportId",
                schema: "tenant",
                table: "tenant_management_report_expenses",
                columns: new[] { "TenantId", "ReportId" });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_management_reports_CreatedByManagerId",
                schema: "tenant",
                table: "tenant_management_reports",
                column: "CreatedByManagerId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_management_reports_SubmittedByManagerId",
                schema: "tenant",
                table: "tenant_management_reports",
                column: "SubmittedByManagerId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_management_reports_TenantId_Year_Quarter",
                schema: "tenant",
                table: "tenant_management_reports",
                columns: new[] { "TenantId", "Year", "Quarter" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_management_reports_UpdatedByManagerId",
                schema: "tenant",
                table: "tenant_management_reports",
                column: "UpdatedByManagerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "apartment_population_histories",
                schema: "tenant");

            migrationBuilder.DropTable(
                name: "tenant_management_report_expenses",
                schema: "tenant");

            migrationBuilder.DropTable(
                name: "tenant_management_reports",
                schema: "tenant");

            migrationBuilder.DropCheckConstraint(
                name: "CK_users_household_member_count_positive",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "household_member_count",
                schema: "identity",
                table: "users");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:identity.staff_status_enum", "working,resigned")
                .Annotation("Npgsql:Enum:identity.user_status_enum", "active,locked,inviting")
                .Annotation("Npgsql:Enum:payment.payment_request_status", "pending,underpaid,paid,cancelled,expired,failed")
                .Annotation("Npgsql:Enum:payment.payment_transaction_status", "received,verified,rejected")
                .Annotation("Npgsql:Enum:payment.payout_batch_status", "created,submitting,processing,partially_succeeded,succeeded,failed,cancelled")
                .Annotation("Npgsql:Enum:payment.payout_item_status_enum", "created,processing,succeeded,failed,cancelled")
                .Annotation("Npgsql:Enum:payment.processing_status_enum", "received,processing,succeeded,failed")
                .Annotation("Npgsql:Enum:payment.provider_owner_scope", "platform,tenant")
                .Annotation("Npgsql:Enum:platform.subscription_invoice_status", "draft,issued,partially_paid,paid,overdue,cancelled")
                .Annotation("Npgsql:Enum:platform.subscription_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .Annotation("Npgsql:Enum:platform.subscription_renewal_request_status", "awaiting_tenant_decision,tenant_declined,awaiting_platform_review,invoice_draft_created,invoice_issued,paid_awaiting_activation,activated,expired")
                .Annotation("Npgsql:Enum:platform.subscription_status_enum", "trial,active,past_due,cancelled,expired")
                .Annotation("Npgsql:Enum:platform.tenant_status_enum", "trial,active,suspended,expired,closed")
                .Annotation("Npgsql:Enum:security.role_scope_enum", "platform,tenant")
                .Annotation("Npgsql:Enum:tenant.apartment_occupancy_status_enum", "available,occupied,maintenance")
                .Annotation("Npgsql:Enum:tenant.complaint_status_enum", "submitted,acknowledged,rejected,resolved")
                .Annotation("Npgsql:Enum:tenant.invitation_status_enum", "accepted,sent,revoked,expired,pending_delivery")
                .Annotation("Npgsql:Enum:tenant.invoice_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_detail_status_enum", "draft,employee_review,employee_confirmed,needs_manager_revision,submitted_for_owner_approval,approved,rejected")
                .Annotation("Npgsql:Enum:tenant.payroll_disbursement_item_status", "ready,processing,succeeded,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_disbursement_status", "ready,issuing,processing,partially_succeeded,succeeded,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
                .Annotation("Npgsql:Enum:tenant.service_kind_enum", "fixed_charge,optional_facility")
                .Annotation("Npgsql:Enum:tenant.service_status_enum", "active,inactive")
                .Annotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .Annotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .Annotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:Enum:identity.staff_status_enum", "working,resigned")
                .OldAnnotation("Npgsql:Enum:identity.user_status_enum", "active,locked,inviting")
                .OldAnnotation("Npgsql:Enum:payment.payment_request_status", "pending,underpaid,paid,cancelled,expired,failed")
                .OldAnnotation("Npgsql:Enum:payment.payment_transaction_status", "received,verified,rejected")
                .OldAnnotation("Npgsql:Enum:payment.payout_batch_status", "created,submitting,processing,partially_succeeded,succeeded,failed,cancelled")
                .OldAnnotation("Npgsql:Enum:payment.payout_item_status_enum", "created,processing,succeeded,failed,cancelled")
                .OldAnnotation("Npgsql:Enum:payment.processing_status_enum", "received,processing,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:payment.provider_owner_scope", "platform,tenant")
                .OldAnnotation("Npgsql:Enum:platform.subscription_invoice_status", "draft,issued,partially_paid,paid,overdue,cancelled")
                .OldAnnotation("Npgsql:Enum:platform.subscription_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .OldAnnotation("Npgsql:Enum:platform.subscription_renewal_request_status", "awaiting_tenant_decision,tenant_declined,awaiting_platform_review,invoice_draft_created,invoice_issued,paid_awaiting_activation,activated,expired")
                .OldAnnotation("Npgsql:Enum:platform.subscription_status_enum", "trial,active,past_due,cancelled,expired")
                .OldAnnotation("Npgsql:Enum:platform.tenant_status_enum", "trial,active,suspended,expired,closed")
                .OldAnnotation("Npgsql:Enum:security.role_scope_enum", "platform,tenant")
                .OldAnnotation("Npgsql:Enum:tenant.apartment_occupancy_status_enum", "available,occupied,maintenance")
                .OldAnnotation("Npgsql:Enum:tenant.complaint_status_enum", "submitted,acknowledged,rejected,resolved")
                .OldAnnotation("Npgsql:Enum:tenant.invitation_status_enum", "accepted,sent,revoked,expired,pending_delivery")
                .OldAnnotation("Npgsql:Enum:tenant.invoice_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_detail_status_enum", "draft,employee_review,employee_confirmed,needs_manager_revision,submitted_for_owner_approval,approved,rejected")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_disbursement_item_status", "ready,processing,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_disbursement_status", "ready,issuing,processing,partially_succeeded,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
                .OldAnnotation("Npgsql:Enum:tenant.service_kind_enum", "fixed_charge,optional_facility")
                .OldAnnotation("Npgsql:Enum:tenant.service_status_enum", "active,inactive")
                .OldAnnotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .OldAnnotation("Npgsql:Enum:tenant.tenant_management_report_status_enum", "draft,submitted")
                .OldAnnotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .OldAnnotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");
        }
    }
}
