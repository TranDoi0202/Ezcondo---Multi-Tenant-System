using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class RemoveObsoletePayrollPayoutInfrastructure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "payroll_disbursement_items",
                schema: "tenant");

            migrationBuilder.DropTable(
                name: "payout_items",
                schema: "payment");

            migrationBuilder.DropTable(
                name: "payroll_disbursements",
                schema: "tenant");

            migrationBuilder.DropTable(
                name: "payout_batches",
                schema: "payment");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:identity.staff_status_enum", "working,resigned")
                .Annotation("Npgsql:Enum:identity.user_status_enum", "active,locked,inviting")
                .Annotation("Npgsql:Enum:payment.payment_request_status", "pending,underpaid,paid,cancelled,expired,failed")
                .Annotation("Npgsql:Enum:payment.payment_transaction_status", "received,verified,rejected")
                .Annotation("Npgsql:Enum:payment.processing_status_enum", "received,processing,succeeded,failed")
                .Annotation("Npgsql:Enum:payment.provider_owner_scope", "platform,tenant")
                .Annotation("Npgsql:Enum:platform.subscription_invoice_status", "draft,issued,partially_paid,paid,overdue,cancelled")
                .Annotation("Npgsql:Enum:platform.subscription_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .Annotation("Npgsql:Enum:platform.subscription_renewal_request_status", "awaiting_tenant_decision,tenant_declined,awaiting_platform_review,invoice_draft_created,invoice_issued,paid_awaiting_activation,activated,expired")
                .Annotation("Npgsql:Enum:platform.subscription_status_enum", "trial,active,past_due,cancelled,expired")
                .Annotation("Npgsql:Enum:platform.tenant_status_enum", "trial,active,suspended,expired,closed")
                .Annotation("Npgsql:Enum:security.role_scope_enum", "platform,tenant")
                .Annotation("Npgsql:Enum:tenant.apartment_occupancy_status_enum", "available,contracted,resident_assigned,maintenance")
                .Annotation("Npgsql:Enum:tenant.complaint_status_enum", "submitted,acknowledged,rejected,resolved")
                .Annotation("Npgsql:Enum:tenant.invitation_status_enum", "accepted,sent,revoked,expired,pending_delivery")
                .Annotation("Npgsql:Enum:tenant.invoice_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_detail_status_enum", "draft,employee_review,employee_confirmed,needs_manager_revision,submitted_for_owner_approval,approved,rejected")
                .Annotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
                .Annotation("Npgsql:Enum:tenant.service_kind_enum", "fixed_charge,optional_facility")
                .Annotation("Npgsql:Enum:tenant.service_status_enum", "active,inactive")
                .Annotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .Annotation("Npgsql:Enum:tenant.tenant_management_report_status_enum", "draft,submitted,approved")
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
                .OldAnnotation("Npgsql:Enum:tenant.apartment_occupancy_status_enum", "available,contracted,resident_assigned,maintenance")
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
                .OldAnnotation("Npgsql:Enum:tenant.tenant_management_report_status_enum", "draft,submitted,approved")
                .OldAnnotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .OldAnnotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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
                .Annotation("Npgsql:Enum:tenant.apartment_occupancy_status_enum", "available,contracted,resident_assigned,maintenance")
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
                .Annotation("Npgsql:Enum:tenant.tenant_management_report_status_enum", "draft,submitted,approved")
                .Annotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .Annotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:Enum:identity.staff_status_enum", "working,resigned")
                .OldAnnotation("Npgsql:Enum:identity.user_status_enum", "active,locked,inviting")
                .OldAnnotation("Npgsql:Enum:payment.payment_request_status", "pending,underpaid,paid,cancelled,expired,failed")
                .OldAnnotation("Npgsql:Enum:payment.payment_transaction_status", "received,verified,rejected")
                .OldAnnotation("Npgsql:Enum:payment.processing_status_enum", "received,processing,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:payment.provider_owner_scope", "platform,tenant")
                .OldAnnotation("Npgsql:Enum:platform.subscription_invoice_status", "draft,issued,partially_paid,paid,overdue,cancelled")
                .OldAnnotation("Npgsql:Enum:platform.subscription_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .OldAnnotation("Npgsql:Enum:platform.subscription_renewal_request_status", "awaiting_tenant_decision,tenant_declined,awaiting_platform_review,invoice_draft_created,invoice_issued,paid_awaiting_activation,activated,expired")
                .OldAnnotation("Npgsql:Enum:platform.subscription_status_enum", "trial,active,past_due,cancelled,expired")
                .OldAnnotation("Npgsql:Enum:platform.tenant_status_enum", "trial,active,suspended,expired,closed")
                .OldAnnotation("Npgsql:Enum:security.role_scope_enum", "platform,tenant")
                .OldAnnotation("Npgsql:Enum:tenant.apartment_occupancy_status_enum", "available,contracted,resident_assigned,maintenance")
                .OldAnnotation("Npgsql:Enum:tenant.complaint_status_enum", "submitted,acknowledged,rejected,resolved")
                .OldAnnotation("Npgsql:Enum:tenant.invitation_status_enum", "accepted,sent,revoked,expired,pending_delivery")
                .OldAnnotation("Npgsql:Enum:tenant.invoice_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_detail_status_enum", "draft,employee_review,employee_confirmed,needs_manager_revision,submitted_for_owner_approval,approved,rejected")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
                .OldAnnotation("Npgsql:Enum:tenant.service_kind_enum", "fixed_charge,optional_facility")
                .OldAnnotation("Npgsql:Enum:tenant.service_status_enum", "active,inactive")
                .OldAnnotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .OldAnnotation("Npgsql:Enum:tenant.tenant_management_report_status_enum", "draft,submitted,approved")
                .OldAnnotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .OldAnnotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.CreateTable(
                name: "payout_batches",
                schema: "payment",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    provider_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    currency = table.Column<string>(type: "char(3)", nullable: false, defaultValue: "VND"),
                    estimated_fee = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    idempotency_key = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    last_synced_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    provider_payload = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'{}'::jsonb"),
                    provider_payout_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    provider_status = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    reference_id = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    status = table.Column<int>(type: "payment.payout_batch_status", nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payout_batches", x => x.id);
                    table.UniqueConstraint("AK_payout_batches_provider_account_id_id", x => new { x.provider_account_id, x.id });
                    table.ForeignKey(
                        name: "FK_payout_batches_provider_accounts_provider_account_id",
                        column: x => x.provider_account_id,
                        principalSchema: "payment",
                        principalTable: "provider_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payout_items",
                schema: "payment",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    provider_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payout_batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    currency = table.Column<string>(type: "char(3)", nullable: false, defaultValue: "VND"),
                    description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    destination_account_ciphertext = table.Column<byte[]>(type: "bytea", nullable: false),
                    destination_account_last4 = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    destination_account_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    destination_bin = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    failure_code = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    failure_message = table.Column<string>(type: "text", nullable: true),
                    provider_status = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    provider_transaction_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    reference_id = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    status = table.Column<int>(type: "payment.payout_item_status_enum", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payout_items", x => x.id);
                    table.UniqueConstraint("AK_payout_items_provider_account_id_id", x => new { x.provider_account_id, x.id });
                    table.CheckConstraint("ck_payout_items_amount", "(amount > 0)");
                    table.CheckConstraint("ck_payout_items_currency", "(currency = 'VND')");
                    table.CheckConstraint("ck_payout_items_failure", "status <> 'failed' OR failure_message IS NOT NULL OR failure_code IS NOT NULL");
                    table.CheckConstraint("ck_payout_items_last4", "(destination_account_last4 ~ '^[0-9]{4}$')");
                    table.ForeignKey(
                        name: "FK_payout_items_payout_batches_provider_account_id_payout_batc~",
                        columns: x => new { x.provider_account_id, x.payout_batch_id },
                        principalSchema: "payment",
                        principalTable: "payout_batches",
                        principalColumns: new[] { "provider_account_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payout_items_provider_accounts_provider_account_id",
                        column: x => x.provider_account_id,
                        principalSchema: "payment",
                        principalTable: "provider_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payroll_disbursements",
                schema: "tenant",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gateway_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    issued_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gateway_payout_batch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    payroll_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    approved_content_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                    approved_payroll_version = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    issued_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    status = table.Column<int>(type: "tenant.payroll_disbursement_status", nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_disbursements", x => x.id);
                    table.UniqueConstraint("AK_payroll_disbursements_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_payroll_disbursement_amount", "(total_amount > 0)");
                    table.CheckConstraint("ck_payroll_disbursement_hash", "(octet_length(approved_content_hash) = 32)");
                    table.CheckConstraint("ck_payroll_disbursement_issued", "((issued_at IS NULL AND issued_by_user_id IS NULL) OR (issued_at IS NOT NULL AND issued_by_user_id IS NOT NULL))");
                    table.CheckConstraint("ck_payroll_disbursement_status_issued", "status = 'ready' OR issued_at IS NOT NULL");
                    table.CheckConstraint("ck_payroll_disbursement_version", "(approved_payroll_version > 0)");
                    table.ForeignKey(
                        name: "FK_payroll_disbursements_payout_batches_gateway_account_id_gat~",
                        columns: x => new { x.gateway_account_id, x.gateway_payout_batch_id },
                        principalSchema: "payment",
                        principalTable: "payout_batches",
                        principalColumns: new[] { "provider_account_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_disbursements_payrolls_tenant_id_payroll_id",
                        columns: x => new { x.tenant_id, x.payroll_id },
                        principalSchema: "tenant",
                        principalTable: "payrolls",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_disbursements_provider_accounts_gateway_account_id",
                        column: x => x.gateway_account_id,
                        principalSchema: "payment",
                        principalTable: "provider_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_disbursements_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "platform",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_disbursements_users_approved_by_user_id",
                        column: x => x.approved_by_user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_disbursements_users_issued_by_user_id",
                        column: x => x.issued_by_user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payroll_disbursement_items",
                schema: "tenant",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    gateway_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gateway_payout_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    payroll_detail_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payroll_disbursement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    destination_account_ciphertext = table.Column<byte[]>(type: "bytea", nullable: false),
                    destination_account_last4 = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    destination_bin = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    recipient_name_snapshot = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    status = table.Column<int>(type: "tenant.payroll_disbursement_item_status", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_disbursement_items", x => x.id);
                    table.CheckConstraint("ck_payroll_item_amount", "(amount > 0)");
                    table.ForeignKey(
                        name: "FK_payroll_disbursement_items_payout_items_gateway_account_id_~",
                        columns: x => new { x.gateway_account_id, x.gateway_payout_item_id },
                        principalSchema: "payment",
                        principalTable: "payout_items",
                        principalColumns: new[] { "provider_account_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_disbursement_items_payroll_details_tenant_id_payrol~",
                        columns: x => new { x.tenant_id, x.payroll_detail_id },
                        principalSchema: "tenant",
                        principalTable: "payroll_details",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_disbursement_items_payroll_disbursements_tenant_id_~",
                        columns: x => new { x.tenant_id, x.payroll_disbursement_id },
                        principalSchema: "tenant",
                        principalTable: "payroll_disbursements",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_disbursement_items_provider_accounts_gateway_accoun~",
                        column: x => x.gateway_account_id,
                        principalSchema: "payment",
                        principalTable: "provider_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_disbursement_items_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "platform",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_disbursement_items_users_staff_user_id",
                        column: x => x.staff_user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_payout_batches_provider_account_id_id",
                schema: "payment",
                table: "payout_batches",
                columns: new[] { "provider_account_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payout_batches_provider_account_id_idempotency_key",
                schema: "payment",
                table: "payout_batches",
                columns: new[] { "provider_account_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payout_batches_provider_account_id_reference_id",
                schema: "payment",
                table: "payout_batches",
                columns: new[] { "provider_account_id", "reference_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payout_batches_reconciliation",
                schema: "payment",
                table: "payout_batches",
                columns: new[] { "provider_account_id", "status", "last_synced_at" },
                filter: "status IN ('submitting', 'processing', 'partially_succeeded')");

            migrationBuilder.CreateIndex(
                name: "ux_payout_batches_provider_id",
                schema: "payment",
                table: "payout_batches",
                columns: new[] { "provider_account_id", "provider_payout_id" },
                unique: true,
                filter: "provider_payout_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_payout_items_batch_status",
                schema: "payment",
                table: "payout_items",
                columns: new[] { "provider_account_id", "payout_batch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_payout_items_provider_account_id_id",
                schema: "payment",
                table: "payout_items",
                columns: new[] { "provider_account_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payout_items_provider_account_id_payout_batch_id_reference_~",
                schema: "payment",
                table: "payout_items",
                columns: new[] { "provider_account_id", "payout_batch_id", "reference_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_payout_items_provider_transaction",
                schema: "payment",
                table: "payout_items",
                columns: new[] { "provider_account_id", "provider_transaction_id" },
                unique: true,
                filter: "provider_transaction_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_disbursement_items_staff_user_id",
                schema: "tenant",
                table: "payroll_disbursement_items",
                column: "staff_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_disbursement_items_tenant_id_payroll_detail_id",
                schema: "tenant",
                table: "payroll_disbursement_items",
                columns: new[] { "tenant_id", "payroll_detail_id" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_disbursement_items_tenant_id_payroll_disbursement_i~",
                schema: "tenant",
                table: "payroll_disbursement_items",
                columns: new[] { "tenant_id", "payroll_disbursement_id", "payroll_detail_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payroll_item_status",
                schema: "tenant",
                table: "payroll_disbursement_items",
                columns: new[] { "tenant_id", "payroll_disbursement_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_payroll_item_gateway",
                schema: "tenant",
                table: "payroll_disbursement_items",
                columns: new[] { "gateway_account_id", "gateway_payout_item_id" },
                unique: true,
                filter: "gateway_payout_item_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_payroll_disbursement_status",
                schema: "tenant",
                table: "payroll_disbursements",
                columns: new[] { "tenant_id", "status", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_disbursements_approved_by_user_id",
                schema: "tenant",
                table: "payroll_disbursements",
                column: "approved_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_disbursements_issued_by_user_id",
                schema: "tenant",
                table: "payroll_disbursements",
                column: "issued_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_disbursements_tenant_id_id",
                schema: "tenant",
                table: "payroll_disbursements",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payroll_disbursements_tenant_id_payroll_id_approved_payroll~",
                schema: "tenant",
                table: "payroll_disbursements",
                columns: new[] { "tenant_id", "payroll_id", "approved_payroll_version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_payroll_disbursement_gateway_batch",
                schema: "tenant",
                table: "payroll_disbursements",
                columns: new[] { "gateway_account_id", "gateway_payout_batch_id" },
                unique: true,
                filter: "gateway_payout_batch_id IS NOT NULL");
        }
    }
}
