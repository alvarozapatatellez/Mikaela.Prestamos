using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSolicitudDocumento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "solicitudes_documentos",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    solicitud_credito_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nombre_archivo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    base64contenido = table.Column<string>(type: "text", nullable: false),
                    tamanio_bytes = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_solicitudes_documentos", x => x.id);
                    table.ForeignKey(
                        name: "fk_solicitudes_documentos_solicitudes_credito_solicitud_credit",
                        column: x => x.solicitud_credito_id,
                        principalSchema: "prestamos",
                        principalTable: "solicitudes_credito",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_documentos_solicitud_credito_id",
                schema: "prestamos",
                table: "solicitudes_documentos",
                column: "solicitud_credito_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_documentos_tenant_id",
                schema: "prestamos",
                table: "solicitudes_documentos",
                column: "tenant_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "solicitudes_documentos",
                schema: "prestamos");
        }
    }
}
