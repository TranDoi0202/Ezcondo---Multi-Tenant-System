using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddDraftPublicationVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "draft_publication_version",
                schema: "tenant",
                table: "payrolls",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "ck_payrolls_draft_publication_version",
                schema: "tenant",
                table: "payrolls",
                sql: "draft_publication_version >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_payrolls_draft_publication_version",
                schema: "tenant",
                table: "payrolls");

            migrationBuilder.DropColumn(
                name: "draft_publication_version",
                schema: "tenant",
                table: "payrolls");
        }
    }
}
