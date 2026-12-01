using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class FixResidentInvitationApartmentTenantBinding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
			migrationBuilder.Sql("""
                ALTER TABLE tenant.invitations
                DROP CONSTRAINT IF EXISTS "FK_invitations_apartments_apartment_id";
                """);

			migrationBuilder.Sql("""
                DROP INDEX IF EXISTS tenant."IX_invitations_apartment_id";
                """);

			migrationBuilder.Sql("""
                ALTER TABLE tenant.invitations
                DROP CONSTRAINT IF EXISTS "AK_invitations_tenant_id_id";
                """);

			migrationBuilder.AddColumn<Guid?>(
	            name: "apartment_id",
	            schema: "tenant",
	            table: "invitations",
	            type: "uuid",
	            nullable: true);

			migrationBuilder.CreateIndex(
                name: "IX_invitations_tenant_id_apartment_id",
                schema: "tenant",
                table: "invitations",
                columns: new[] { "tenant_id", "apartment_id" });

            migrationBuilder.AddForeignKey(
                name: "FK_invitations_apartments_tenant_id_apartment_id",
                schema: "tenant",
                table: "invitations",
                columns: new[] { "tenant_id", "apartment_id" },
                principalSchema: "tenant",
                principalTable: "apartments",
                principalColumns: new[] { "tenant_id", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_invitations_apartments_tenant_id_apartment_id",
                schema: "tenant",
                table: "invitations");

            migrationBuilder.DropIndex(
                name: "IX_invitations_tenant_id_apartment_id",
                schema: "tenant",
                table: "invitations");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_invitations_tenant_id_id",
                schema: "tenant",
                table: "invitations",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_invitations_apartment_id",
                schema: "tenant",
                table: "invitations",
                column: "apartment_id");

            migrationBuilder.AddForeignKey(
                name: "FK_invitations_apartments_apartment_id",
                schema: "tenant",
                table: "invitations",
                column: "apartment_id",
                principalSchema: "tenant",
                principalTable: "apartments",
                principalColumn: "id");
        }
    }
}
