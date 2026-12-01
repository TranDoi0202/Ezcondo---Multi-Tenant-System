using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantInvoicePublicationAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "published_by_staff",
                schema: "tenant",
                table: "invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_invoices_published_by_staff",
                schema: "tenant",
                table: "invoices",
                column: "published_by_staff");

            migrationBuilder.AddForeignKey(
                name: "FK_invoices_users_published_by_staff",
                schema: "tenant",
                table: "invoices",
                column: "published_by_staff",
                principalSchema: "identity",
                principalTable: "users",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_invoices_users_published_by_staff",
                schema: "tenant",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "IX_invoices_published_by_staff",
                schema: "tenant",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "published_by_staff",
                schema: "tenant",
                table: "invoices");
        }
    }
}
