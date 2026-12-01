using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddApartmentOperationalFieldsAndEditHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "building_block",
                schema: "tenant",
                table: "apartments",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "floor",
                schema: "tenant",
                table: "apartments",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "internal_note",
                schema: "tenant",
                table: "apartments",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "apartment_edit_histories",
                schema: "tenant",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    apartment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    edited_by_staff = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    changed_fields_json = table.Column<string>(type: "jsonb", nullable: false),
                    before_values_json = table.Column<string>(type: "jsonb", nullable: false),
                    after_values_json = table.Column<string>(type: "jsonb", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_apartment_edit_histories", x => x.id);
                    table.ForeignKey(
                        name: "FK_apartment_edit_histories_apartments_tenant_id_apartment_id",
                        columns: x => new { x.tenant_id, x.apartment_id },
                        principalSchema: "tenant",
                        principalTable: "apartments",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_apartment_edit_histories_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "platform",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_apartment_edit_histories_users_edited_by_staff",
                        column: x => x.edited_by_staff,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_tenant_apartments_floor_non_negative",
                schema: "tenant",
                table: "apartments",
                sql: "floor IS NULL OR floor >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_apartment_edit_histories_edited_by_staff",
                schema: "tenant",
                table: "apartment_edit_histories",
                column: "edited_by_staff");

            migrationBuilder.CreateIndex(
                name: "IX_apartment_edit_histories_tenant_id_apartment_id_created_at",
                schema: "tenant",
                table: "apartment_edit_histories",
                columns: new[] { "tenant_id", "apartment_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "apartment_edit_histories",
                schema: "tenant");

            migrationBuilder.DropCheckConstraint(
                name: "CK_tenant_apartments_floor_non_negative",
                schema: "tenant",
                table: "apartments");

            migrationBuilder.DropColumn(
                name: "building_block",
                schema: "tenant",
                table: "apartments");

            migrationBuilder.DropColumn(
                name: "floor",
                schema: "tenant",
                table: "apartments");

            migrationBuilder.DropColumn(
                name: "internal_note",
                schema: "tenant",
                table: "apartments");
        }
    }
}
