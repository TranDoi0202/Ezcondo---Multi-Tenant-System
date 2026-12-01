using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class FilterDeletedContractsFromContractNumberIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_contracts_tenant_id_apartment_id",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropIndex(
                name: "IX_contracts_tenant_id_contract_no",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "contract_url",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.AddColumn<string>(
                name: "content_type",
                schema: "tenant",
                table: "contracts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "file_size_bytes",
                schema: "tenant",
                table: "contracts",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "original_file_name",
                schema: "tenant",
                table: "contracts",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "resident_id",
                schema: "tenant",
                table: "contracts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sha256_hash",
                schema: "tenant",
                table: "contracts",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "storage_key",
                schema: "tenant",
                table: "contracts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_contracts_resident_id",
                schema: "tenant",
                table: "contracts",
                column: "resident_id");

            migrationBuilder.CreateIndex(
                name: "IX_contracts_tenant_id_apartment_id_starts_at_ends_at",
                schema: "tenant",
                table: "contracts",
                columns: new[] { "tenant_id", "apartment_id", "starts_at", "ends_at" });

            migrationBuilder.CreateIndex(
                name: "IX_contracts_tenant_id_contract_no",
                schema: "tenant",
                table: "contracts",
                columns: new[] { "tenant_id", "contract_no" },
                unique: true,
                filter: "\"is_deleted\" = false");

            migrationBuilder.AddCheckConstraint(
                name: "ck_contracts_file_size_positive",
                schema: "tenant",
                table: "contracts",
                sql: "file_size_bytes > 0");

            migrationBuilder.AddForeignKey(
                name: "FK_contracts_users_resident_id",
                schema: "tenant",
                table: "contracts",
                column: "resident_id",
                principalSchema: "identity",
                principalTable: "users",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_contracts_users_resident_id",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropIndex(
                name: "IX_contracts_resident_id",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropIndex(
                name: "IX_contracts_tenant_id_apartment_id_starts_at_ends_at",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropIndex(
                name: "IX_contracts_tenant_id_contract_no",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_contracts_file_size_positive",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "content_type",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "file_size_bytes",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "original_file_name",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "resident_id",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "sha256_hash",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "storage_key",
                schema: "tenant",
                table: "contracts");

            migrationBuilder.AddColumn<string>(
                name: "contract_url",
                schema: "tenant",
                table: "contracts",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_contracts_tenant_id_apartment_id",
                schema: "tenant",
                table: "contracts",
                columns: new[] { "tenant_id", "apartment_id" });

            migrationBuilder.CreateIndex(
                name: "IX_contracts_tenant_id_contract_no",
                schema: "tenant",
                table: "contracts",
                columns: new[] { "tenant_id", "contract_no" },
                unique: true);
        }
    }
}
