using System;
using EzCondo.BackEndServer.Data.Enums;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddApartmentOccupancyStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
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
                .Annotation("Npgsql:Enum:tenant.invitation_status_enum", "accepted,sent,revoked,expired,pending_delivery")
                .Annotation("Npgsql:Enum:tenant.invoice_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_disbursement_item_status", "ready,processing,succeeded,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_disbursement_status", "ready,issuing,processing,partially_succeeded,succeeded,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
                .Annotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .Annotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .Annotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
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
                .OldAnnotation("Npgsql:Enum:tenant.invitation_status_enum", "accepted,sent,revoked,expired,pending_delivery")
                .OldAnnotation("Npgsql:Enum:tenant.invoice_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_disbursement_item_status", "ready,processing,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_disbursement_status", "ready,issuing,processing,partially_succeeded,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
                .OldAnnotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .OldAnnotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .OldAnnotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.AddColumn<ApartmentOccupancyStatusEnum>(
                name: "occupancy_status",
                schema: "tenant",
                table: "apartments",
                type: "tenant.apartment_occupancy_status_enum",
                nullable: false,
                defaultValue: ApartmentOccupancyStatusEnum.Available);

			migrationBuilder.Sql("""
                UPDATE tenant.apartments a
                SET occupancy_status =
                    CASE
                        WHEN a.apartment_renter IS NOT NULL
                             OR EXISTS (
                                 SELECT 1
                                 FROM tenant.contracts c
                                 WHERE c.tenant_id = a.tenant_id
                                   AND c.apartment_id = a.id
                                   AND c.is_deleted = false
                                   AND c.starts_at <= CURRENT_TIMESTAMP
                                   AND c.ends_at > CURRENT_TIMESTAMP
                             )
                        THEN 'occupied'::tenant.apartment_occupancy_status_enum
                        ELSE 'available'::tenant.apartment_occupancy_status_enum
                    END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_invitations_apartments_apartment_id",
                schema: "tenant",
                table: "invitations");

            migrationBuilder.DropIndex(
                name: "IX_invitations_apartment_id",
                schema: "tenant",
                table: "invitations");

            migrationBuilder.DropColumn(
                name: "apartment_id",
                schema: "tenant",
                table: "invitations");

            migrationBuilder.DropColumn(
                name: "occupancy_status",
                schema: "tenant",
                table: "apartments");

            migrationBuilder.AlterDatabase()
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
                .Annotation("Npgsql:Enum:tenant.invitation_status_enum", "accepted,sent,revoked,expired,pending_delivery")
                .Annotation("Npgsql:Enum:tenant.invoice_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_disbursement_item_status", "ready,processing,succeeded,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_disbursement_status", "ready,issuing,processing,partially_succeeded,succeeded,failed")
                .Annotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
                .Annotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .Annotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .Annotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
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
                .OldAnnotation("Npgsql:Enum:tenant.invitation_status_enum", "accepted,sent,revoked,expired,pending_delivery")
                .OldAnnotation("Npgsql:Enum:tenant.invoice_payment_attempt_status", "pending,partially_paid,paid,cancelled,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_disbursement_item_status", "ready,processing,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_disbursement_status", "ready,issuing,processing,partially_succeeded,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:tenant.payroll_status_enum", "draft,pending_approval,approved,rejected,published")
                .OldAnnotation("Npgsql:Enum:tenant.tenant_invoice_status", "draft,pending_approval,approved,rejected,published,paid,unpaid")
                .OldAnnotation("Npgsql:Enum:tenant.utility_type_enum", "electricity,water")
                .OldAnnotation("Npgsql:Enum:tenant.vehicle_type_enum", "bicycle,motorbike,car")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");
        }
    }
}
