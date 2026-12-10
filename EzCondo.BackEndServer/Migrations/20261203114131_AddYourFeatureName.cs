using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddYourFeatureName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "approved_at",
                schema: "tenant",
                table: "payrolls",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "approved_by_owner_id",
                schema: "tenant",
                table: "payrolls",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "submitted_at",
                schema: "tenant",
                table: "payrolls",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "submitted_by_manager_id",
                schema: "tenant",
                table: "payrolls",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_payrolls_approved_by_owner_id",
                schema: "tenant",
                table: "payrolls",
                column: "approved_by_owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_payrolls_submitted_by_manager_id",
                schema: "tenant",
                table: "payrolls",
                column: "submitted_by_manager_id");

            migrationBuilder.AddForeignKey(
                name: "FK_payrolls_users_approved_by_owner_id",
                schema: "tenant",
                table: "payrolls",
                column: "approved_by_owner_id",
                principalSchema: "identity",
                principalTable: "users",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payrolls_users_submitted_by_manager_id",
                schema: "tenant",
                table: "payrolls",
                column: "submitted_by_manager_id",
                principalSchema: "identity",
                principalTable: "users",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_payrolls_users_approved_by_owner_id",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropForeignKey(
                name: "FK_payrolls_users_submitted_by_manager_id",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropIndex(
                name: "IX_payrolls_approved_by_owner_id",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropIndex(
                name: "IX_payrolls_submitted_by_manager_id",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "approved_at",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "approved_by_owner_id",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "submitted_at",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "submitted_by_manager_id",
                schema: "tenant",
                table: "payrolls");
        }
    }
}
