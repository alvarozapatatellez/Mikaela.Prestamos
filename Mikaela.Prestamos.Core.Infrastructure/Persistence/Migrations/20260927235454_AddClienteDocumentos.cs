using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClienteDocumentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cliente_documentos",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nombre_archivo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    tamanio_bytes = table.Column<long>(type: "bigint", nullable: false),
                    object_key = table.Column<string>(type: "text", nullable: true),
                    public_url = table.Column<string>(type: "text", nullable: true),
                    solicitud_credito_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cliente_documentos", x => x.id);
                    table.ForeignKey(
                        name: "fk_cliente_documentos_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalSchema: "prestamos",
                        principalTable: "clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_cliente_documentos_cliente_id",
                schema: "prestamos",
                table: "cliente_documentos",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_cliente_documentos_tenant_id_cliente_id_tipo",
                schema: "prestamos",
                table: "cliente_documentos",
                columns: new[] { "tenant_id", "cliente_id", "tipo" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cliente_documentos",
                schema: "prestamos");
        }
    }
}
