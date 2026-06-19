using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixParametroGeneralUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_parametros_generales_clave",
                schema: "prestamos",
                table: "parametros_generales");

            migrationBuilder.CreateIndex(
                name: "ix_parametros_generales_tenant_id_clave",
                schema: "prestamos",
                table: "parametros_generales",
                columns: new[] { "tenant_id", "clave" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_parametros_generales_tenant_id_clave",
                schema: "prestamos",
                table: "parametros_generales");

            migrationBuilder.CreateIndex(
                name: "ix_parametros_generales_clave",
                schema: "prestamos",
                table: "parametros_generales",
                column: "clave",
                unique: true);
        }
    }
}
