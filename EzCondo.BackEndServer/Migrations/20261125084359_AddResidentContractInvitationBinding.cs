using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddResidentContractInvitationBinding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_invitations_active_tenant_role",
                schema: "tenant",
                table: "invitations");

            migrationBuilder.AddColumn<Guid>(
                name: "contract_id",
                schema: "tenant",
                table: "invitations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_invitations_tenant_id_id",
                schema: "tenant",
                table: "invitations",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_contracts_tenant_id_id",
                schema: "tenant",
                table: "contracts",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.CreateIndex(
                name: "ux_invitations_active_tenant_contract",
                schema: "tenant",
                table: "invitations",
                columns: new[] { "tenant_id", "contract_id" },
                unique: true,
                filter: "contract_id IS NOT NULL AND status IN ('pending_delivery', 'sent') AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ux_invitations_active_tenant_role_email",
                schema: "tenant",
                table: "invitations",
                columns: new[] { "tenant_id", "role_id", "email" },
                unique: true,
                filter: "contract_id IS NULL AND status IN ('pending_delivery', 'sent') AND is_deleted = false");

            migrationBuilder.AddForeignKey(
                name: "FK_invitations_contracts_tenant_id_contract_id",
                schema: "tenant",
                table: "invitations",
                columns: new[] { "tenant_id", "contract_id" },
                principalSchema: "tenant",
                principalTable: "contracts",
                principalColumns: new[] { "tenant_id", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_invitations_contracts_tenant_id_contract_id",
                schema: "tenant",
                table: "invitations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_invitations_tenant_id_id",
                schema: "tenant",
                table: "invitations");

            migrationBuilder.DropIndex(
                name: "ux_invitations_active_tenant_contract",
                schema: "tenant",
                table: "invitations");

            migrationBuilder.DropIndex(
                name: "ux_invitations_active_tenant_role_email",
                schema: "tenant",
                table: "invitations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_contracts_tenant_id_id",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "contract_id",
                schema: "tenant",
                table: "invitations");

            migrationBuilder.CreateIndex(
                name: "ux_invitations_active_tenant_role",
                schema: "tenant",
                table: "invitations",
                columns: new[] { "tenant_id", "role_id" },
                unique: true,
                filter: "status IN ('pending_delivery', 'sent') AND is_deleted = false");
        }
    }
}
