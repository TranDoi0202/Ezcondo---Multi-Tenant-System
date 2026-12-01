using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffSalaryAndPayrollFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_users_email_or_phone_number_not_null",
                schema: "identity",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_tenant_payrolls_netpay_positive",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropCheckConstraint(
                name: "CK_tenant_payroll_details_allowance_positive",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropCheckConstraint(
                name: "CK_tenant_payroll_details_base_salary_positive",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropCheckConstraint(
                name: "CK_tenant_payroll_details_deduction_positive",
                schema: "tenant",
                table: "payroll_details");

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
                .OldAnnotation("Npgsql:Enum:tenant.payroll_disbursement_item_status", "ready,processing,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_disbursement_status", "ready,issuing,processing,partially_succeeded,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
                .OldAnnotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .OldAnnotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .OldAnnotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.AddColumn<decimal>(
                name: "monthly_base_salary",
                schema: "identity",
                table: "users",
                type: "numeric(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "standard_daily_salary",
                schema: "identity",
                table: "users",
                type: "numeric(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "standard_working_days",
                schema: "identity",
                table: "users",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "payment_date",
                schema: "tenant",
                table: "payrolls",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "payroll_month",
                schema: "tenant",
                table: "payrolls",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "period_from",
                schema: "tenant",
                table: "payrolls",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "period_to",
                schema: "tenant",
                table: "payrolls",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<decimal>(
                name: "total_additional_working_day_amount",
                schema: "tenant",
                table: "payrolls",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "total_allowance",
                schema: "tenant",
                table: "payrolls",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "total_base_salary",
                schema: "tenant",
                table: "payrolls",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "total_bonus",
                schema: "tenant",
                table: "payrolls",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "total_deduction",
                schema: "tenant",
                table: "payrolls",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "total_penalty",
                schema: "tenant",
                table: "payrolls",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "additional_working_day_amount",
                schema: "tenant",
                table: "payroll_details",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "bonus_amount",
                schema: "tenant",
                table: "payroll_details",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "employee_note",
                schema: "tenant",
                table: "payroll_details",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "manager_note",
                schema: "tenant",
                table: "payroll_details",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "net_amount",
                schema: "tenant",
                table: "payroll_details",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "overtime_holiday_days",
                schema: "tenant",
                table: "payroll_details",
                type: "numeric(8,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "overtime_weekend_days",
                schema: "tenant",
                table: "payroll_details",
                type: "numeric(8,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "paid_leave_day",
                schema: "tenant",
                table: "payroll_details",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "penalty_amount",
                schema: "tenant",
                table: "payroll_details",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "staff_email_snapshot",
                schema: "tenant",
                table: "payroll_details",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "staff_full_name_snapshot",
                schema: "tenant",
                table: "payroll_details",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "standard_daily_salary",
                schema: "tenant",
                table: "payroll_details",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "standard_working_day",
                schema: "tenant",
                table: "payroll_details",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "status",
                schema: "tenant",
                table: "payroll_details",
                type: "tenant.payroll_detail_status_enum",
                nullable: false,
                defaultValueSql: "'draft'::tenant.payroll_detail_status_enum");

            migrationBuilder.AddColumn<decimal>(
                name: "unpaid_leave_day",
                schema: "tenant",
                table: "payroll_details",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "unpaid_leave_deduction",
                schema: "tenant",
                table: "payroll_details",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_users_salary_fields_consistent",
                schema: "identity",
                table: "users",
                sql: "(\r\n	monthly_base_salary IS NULL\r\n	AND standard_working_days IS NULL\r\n	AND standard_daily_salary IS NULL\r\n)\r\nOR\r\n(\r\n	monthly_base_salary > 0\r\n	AND standard_working_days = 26\r\n	AND standard_daily_salary =\r\n		round(monthly_base_salary / 26::numeric, 2)\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_users_tenant_email_not_blank",
                schema: "identity",
                table: "users",
                sql: "tenant_id IS NULL OR (email IS NOT NULL AND btrim(email) <> '')");

            migrationBuilder.CreateIndex(
                name: "ux_payrolls_tenant_payroll_month",
                schema: "tenant",
                table: "payrolls",
                columns: new[] { "tenant_id", "payroll_month" },
                unique: true,
                filter: "\"is_deleted\" = false");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payrolls_netpay_non_negative",
                schema: "tenant",
                table: "payrolls",
                sql: "netpay >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payroll_details_additional_working_day_amount_non_negative",
                schema: "tenant",
                table: "payroll_details",
                sql: "additional_working_day_amount >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payroll_details_allowance_non_negative",
                schema: "tenant",
                table: "payroll_details",
                sql: "allowance >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payroll_details_base_salary_non_negative",
                schema: "tenant",
                table: "payroll_details",
                sql: "base_salary >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payroll_details_bonus_non_negative",
                schema: "tenant",
                table: "payroll_details",
                sql: "bonus_amount >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payroll_details_deduction_non_negative",
                schema: "tenant",
                table: "payroll_details",
                sql: "deduction >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payroll_details_net_amount_non_negative",
                schema: "tenant",
                table: "payroll_details",
                sql: "net_amount >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payroll_details_overtime_holiday_days_non_negative",
                schema: "tenant",
                table: "payroll_details",
                sql: "overtime_holiday_days >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payroll_details_overtime_weekend_days_non_negative",
                schema: "tenant",
                table: "payroll_details",
                sql: "overtime_weekend_days >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payroll_details_penalty_non_negative",
                schema: "tenant",
                table: "payroll_details",
                sql: "penalty_amount >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payroll_details_unpaid_leave_deduction_non_negative",
                schema: "tenant",
                table: "payroll_details",
                sql: "unpaid_leave_deduction >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_users_salary_fields_consistent",
                schema: "identity",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_users_tenant_email_not_blank",
                schema: "identity",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ux_payrolls_tenant_payroll_month",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payrolls_netpay_non_negative",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payroll_details_additional_working_day_amount_non_negative",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payroll_details_allowance_non_negative",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payroll_details_base_salary_non_negative",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payroll_details_bonus_non_negative",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payroll_details_deduction_non_negative",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payroll_details_net_amount_non_negative",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payroll_details_overtime_holiday_days_non_negative",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payroll_details_overtime_weekend_days_non_negative",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payroll_details_penalty_non_negative",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payroll_details_unpaid_leave_deduction_non_negative",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "monthly_base_salary",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "standard_daily_salary",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "standard_working_days",
                schema: "identity",
                table: "users");

            migrationBuilder.DropColumn(
                name: "payment_date",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "payroll_month",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "period_from",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "period_to",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "total_additional_working_day_amount",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "total_allowance",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "total_base_salary",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "total_bonus",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "total_deduction",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "total_penalty",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "additional_working_day_amount",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "bonus_amount",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "employee_note",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "manager_note",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "net_amount",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "overtime_holiday_days",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "overtime_weekend_days",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "paid_leave_day",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "penalty_amount",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "staff_email_snapshot",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "staff_full_name_snapshot",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "standard_daily_salary",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "standard_working_day",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "status",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "unpaid_leave_day",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "unpaid_leave_deduction",
                schema: "tenant",
                table: "payroll_details");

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
                .Annotation("Npgsql:Enum:tenant.payroll_disbursement_item_status", "ready,processing,succeeded,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_disbursement_status", "ready,issuing,processing,partially_succeeded,succeeded,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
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
                .OldAnnotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .OldAnnotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .OldAnnotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.AddCheckConstraint(
                name: "CK_users_email_or_phone_number_not_null",
                schema: "identity",
                table: "users",
                sql: "email IS NOT NULL OR phone_number IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_tenant_payrolls_netpay_positive",
                schema: "tenant",
                table: "payrolls",
                sql: "netpay >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_tenant_payroll_details_allowance_positive",
                schema: "tenant",
                table: "payroll_details",
                sql: "allowance >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_tenant_payroll_details_base_salary_positive",
                schema: "tenant",
                table: "payroll_details",
                sql: "base_salary > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_tenant_payroll_details_deduction_positive",
                schema: "tenant",
                table: "payroll_details",
                sql: "deduction >= 0");
        }
    }
}
