using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPrestamoCodigo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "codigo",
                schema: "prestamos",
                table: "prestamos",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_codigo",
                schema: "prestamos",
                table: "prestamos",
                column: "codigo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_prestamos_codigo",
                schema: "prestamos",
                table: "prestamos");

            migrationBuilder.DropColumn(
                name: "codigo",
                schema: "prestamos",
                table: "prestamos");
        }
    }
}
