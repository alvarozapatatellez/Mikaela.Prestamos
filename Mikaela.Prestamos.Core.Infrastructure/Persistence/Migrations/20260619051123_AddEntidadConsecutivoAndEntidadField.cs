using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEntidadConsecutivoAndEntidadField : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "entidad",
                schema: "prestamos",
                table: "consecutivos",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "entidades_consecutivo",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    requiere_consecutivo = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_entidades_consecutivo", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_consecutivos_tenant_id_entidad",
                schema: "prestamos",
                table: "consecutivos",
                columns: new[] { "tenant_id", "entidad" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_entidades_consecutivo_codigo",
                schema: "prestamos",
                table: "entidades_consecutivo",
                column: "codigo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "entidades_consecutivo",
                schema: "prestamos");

            migrationBuilder.DropIndex(
                name: "ix_consecutivos_tenant_id_entidad",
                schema: "prestamos",
                table: "consecutivos");

            migrationBuilder.DropColumn(
                name: "entidad",
                schema: "prestamos",
                table: "consecutivos");
        }
    }
}
