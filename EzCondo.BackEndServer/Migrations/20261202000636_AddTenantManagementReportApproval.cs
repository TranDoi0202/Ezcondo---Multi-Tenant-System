using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantManagementReportApproval : Migration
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

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ApprovedAt",
                schema: "tenant",
                table: "tenant_management_reports",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ApprovedByOwnerId",
                schema: "tenant",
                table: "tenant_management_reports",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_management_reports_ApprovedByOwnerId",
                schema: "tenant",
                table: "tenant_management_reports",
                column: "ApprovedByOwnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_tenant_management_reports_users_ApprovedByOwnerId",
                schema: "tenant",
                table: "tenant_management_reports",
                column: "ApprovedByOwnerId",
                principalSchema: "identity",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tenant_management_reports_users_ApprovedByOwnerId",
                schema: "tenant",
                table: "tenant_management_reports");

            migrationBuilder.DropIndex(
                name: "IX_tenant_management_reports_ApprovedByOwnerId",
                schema: "tenant",
                table: "tenant_management_reports");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                schema: "tenant",
                table: "tenant_management_reports");

            migrationBuilder.DropColumn(
                name: "ApprovedByOwnerId",
                schema: "tenant",
                table: "tenant_management_reports");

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
                .OldAnnotation("Npgsql:Enum:tenant.tenant_management_report_status_enum", "draft,submitted,approved")
                .OldAnnotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .OldAnnotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");
        }
    }
}
