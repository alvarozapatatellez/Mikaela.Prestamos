using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MakeCatalogsPerTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_tipos_visita_nombre",
                schema: "prestamos",
                table: "tipos_visita");

            migrationBuilder.DropIndex(
                name: "ix_tipos_prestamo_nombre",
                schema: "prestamos",
                table: "tipos_prestamo");

            migrationBuilder.DropIndex(
                name: "ix_tipos_persona_nombre",
                schema: "prestamos",
                table: "tipos_persona");

            migrationBuilder.DropIndex(
                name: "ix_tipos_gestion_nombre",
                schema: "prestamos",
                table: "tipos_gestion");

            migrationBuilder.DropIndex(
                name: "ix_tipos_documento_nombre",
                schema: "prestamos",
                table: "tipos_documento");

            migrationBuilder.DropIndex(
                name: "ix_tipos_cuota_nombre",
                schema: "prestamos",
                table: "tipos_cuota");

            migrationBuilder.DropIndex(
                name: "ix_tipos_acceso_nombre",
                schema: "prestamos",
                table: "tipos_acceso");

            migrationBuilder.DropIndex(
                name: "ix_metodos_pago_nombre",
                schema: "prestamos",
                table: "metodos_pago");

            migrationBuilder.DropIndex(
                name: "ix_estados_solicitud_nombre",
                schema: "prestamos",
                table: "estados_solicitud");

            migrationBuilder.DropIndex(
                name: "ix_estados_ruta_nombre",
                schema: "prestamos",
                table: "estados_ruta");

            migrationBuilder.DropIndex(
                name: "ix_estados_prestamo_nombre",
                schema: "prestamos",
                table: "estados_prestamo");

            migrationBuilder.DropIndex(
                name: "ix_estados_gestion_cobranza_nombre",
                schema: "prestamos",
                table: "estados_gestion_cobranza");

            migrationBuilder.DropIndex(
                name: "ix_estados_cuota_nombre",
                schema: "prestamos",
                table: "estados_cuota");

            migrationBuilder.DropIndex(
                name: "ix_estados_agenda_nombre",
                schema: "prestamos",
                table: "estados_agenda");

            migrationBuilder.DropIndex(
                name: "ix_clasificaciones_cliente_nombre",
                schema: "prestamos",
                table: "clasificaciones_cliente");

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_visita",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_prestamo",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_persona",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_gestion",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_documento",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_cuota",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_acceso",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "metodos_pago",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_solicitud",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_ruta",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_prestamo",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_gestion_cobranza",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_cuota",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_agenda",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                schema: "prestamos",
                table: "clasificaciones_cliente",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "ix_tipos_visita_tenant_id",
                schema: "prestamos",
                table: "tipos_visita",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_visita_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_visita",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_prestamo_tenant_id",
                schema: "prestamos",
                table: "tipos_prestamo",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_prestamo_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_prestamo",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_persona_tenant_id",
                schema: "prestamos",
                table: "tipos_persona",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_persona_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_persona",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_gestion_tenant_id",
                schema: "prestamos",
                table: "tipos_gestion",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_gestion_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_gestion",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_documento_tenant_id",
                schema: "prestamos",
                table: "tipos_documento",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_documento_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_documento",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_cuota_tenant_id",
                schema: "prestamos",
                table: "tipos_cuota",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_cuota_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_cuota",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_acceso_tenant_id",
                schema: "prestamos",
                table: "tipos_acceso",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_acceso_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_acceso",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_metodos_pago_tenant_id",
                schema: "prestamos",
                table: "metodos_pago",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_metodos_pago_tenant_id_nombre",
                schema: "prestamos",
                table: "metodos_pago",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_solicitud_tenant_id",
                schema: "prestamos",
                table: "estados_solicitud",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_estados_solicitud_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_solicitud",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_ruta_tenant_id",
                schema: "prestamos",
                table: "estados_ruta",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_estados_ruta_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_ruta",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_prestamo_tenant_id",
                schema: "prestamos",
                table: "estados_prestamo",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_estados_prestamo_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_prestamo",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_gestion_cobranza_tenant_id",
                schema: "prestamos",
                table: "estados_gestion_cobranza",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_estados_gestion_cobranza_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_gestion_cobranza",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_cuota_tenant_id",
                schema: "prestamos",
                table: "estados_cuota",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_estados_cuota_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_cuota",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_agenda_tenant_id",
                schema: "prestamos",
                table: "estados_agenda",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_estados_agenda_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_agenda",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_clasificaciones_cliente_tenant_id",
                schema: "prestamos",
                table: "clasificaciones_cliente",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_clasificaciones_cliente_tenant_id_nombre",
                schema: "prestamos",
                table: "clasificaciones_cliente",
                columns: new[] { "tenant_id", "nombre" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_tipos_visita_tenant_id",
                schema: "prestamos",
                table: "tipos_visita");

            migrationBuilder.DropIndex(
                name: "ix_tipos_visita_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_visita");

            migrationBuilder.DropIndex(
                name: "ix_tipos_prestamo_tenant_id",
                schema: "prestamos",
                table: "tipos_prestamo");

            migrationBuilder.DropIndex(
                name: "ix_tipos_prestamo_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_prestamo");

            migrationBuilder.DropIndex(
                name: "ix_tipos_persona_tenant_id",
                schema: "prestamos",
                table: "tipos_persona");

            migrationBuilder.DropIndex(
                name: "ix_tipos_persona_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_persona");

            migrationBuilder.DropIndex(
                name: "ix_tipos_gestion_tenant_id",
                schema: "prestamos",
                table: "tipos_gestion");

            migrationBuilder.DropIndex(
                name: "ix_tipos_gestion_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_gestion");

            migrationBuilder.DropIndex(
                name: "ix_tipos_documento_tenant_id",
                schema: "prestamos",
                table: "tipos_documento");

            migrationBuilder.DropIndex(
                name: "ix_tipos_documento_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_documento");

            migrationBuilder.DropIndex(
                name: "ix_tipos_cuota_tenant_id",
                schema: "prestamos",
                table: "tipos_cuota");

            migrationBuilder.DropIndex(
                name: "ix_tipos_cuota_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_cuota");

            migrationBuilder.DropIndex(
                name: "ix_tipos_acceso_tenant_id",
                schema: "prestamos",
                table: "tipos_acceso");

            migrationBuilder.DropIndex(
                name: "ix_tipos_acceso_tenant_id_nombre",
                schema: "prestamos",
                table: "tipos_acceso");

            migrationBuilder.DropIndex(
                name: "ix_metodos_pago_tenant_id",
                schema: "prestamos",
                table: "metodos_pago");

            migrationBuilder.DropIndex(
                name: "ix_metodos_pago_tenant_id_nombre",
                schema: "prestamos",
                table: "metodos_pago");

            migrationBuilder.DropIndex(
                name: "ix_estados_solicitud_tenant_id",
                schema: "prestamos",
                table: "estados_solicitud");

            migrationBuilder.DropIndex(
                name: "ix_estados_solicitud_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_solicitud");

            migrationBuilder.DropIndex(
                name: "ix_estados_ruta_tenant_id",
                schema: "prestamos",
                table: "estados_ruta");

            migrationBuilder.DropIndex(
                name: "ix_estados_ruta_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_ruta");

            migrationBuilder.DropIndex(
                name: "ix_estados_prestamo_tenant_id",
                schema: "prestamos",
                table: "estados_prestamo");

            migrationBuilder.DropIndex(
                name: "ix_estados_prestamo_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_prestamo");

            migrationBuilder.DropIndex(
                name: "ix_estados_gestion_cobranza_tenant_id",
                schema: "prestamos",
                table: "estados_gestion_cobranza");

            migrationBuilder.DropIndex(
                name: "ix_estados_gestion_cobranza_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_gestion_cobranza");

            migrationBuilder.DropIndex(
                name: "ix_estados_cuota_tenant_id",
                schema: "prestamos",
                table: "estados_cuota");

            migrationBuilder.DropIndex(
                name: "ix_estados_cuota_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_cuota");

            migrationBuilder.DropIndex(
                name: "ix_estados_agenda_tenant_id",
                schema: "prestamos",
                table: "estados_agenda");

            migrationBuilder.DropIndex(
                name: "ix_estados_agenda_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_agenda");

            migrationBuilder.DropIndex(
                name: "ix_clasificaciones_cliente_tenant_id",
                schema: "prestamos",
                table: "clasificaciones_cliente");

            migrationBuilder.DropIndex(
                name: "ix_clasificaciones_cliente_tenant_id_nombre",
                schema: "prestamos",
                table: "clasificaciones_cliente");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_visita");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_prestamo");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_persona");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_gestion");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_documento");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_cuota");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "tipos_acceso");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "metodos_pago");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_solicitud");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_ruta");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_prestamo");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_gestion_cobranza");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_cuota");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "estados_agenda");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                schema: "prestamos",
                table: "clasificaciones_cliente");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_visita_nombre",
                schema: "prestamos",
                table: "tipos_visita",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_prestamo_nombre",
                schema: "prestamos",
                table: "tipos_prestamo",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_persona_nombre",
                schema: "prestamos",
                table: "tipos_persona",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_gestion_nombre",
                schema: "prestamos",
                table: "tipos_gestion",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_documento_nombre",
                schema: "prestamos",
                table: "tipos_documento",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_cuota_nombre",
                schema: "prestamos",
                table: "tipos_cuota",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_acceso_nombre",
                schema: "prestamos",
                table: "tipos_acceso",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_metodos_pago_nombre",
                schema: "prestamos",
                table: "metodos_pago",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_solicitud_nombre",
                schema: "prestamos",
                table: "estados_solicitud",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_ruta_nombre",
                schema: "prestamos",
                table: "estados_ruta",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_prestamo_nombre",
                schema: "prestamos",
                table: "estados_prestamo",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_gestion_cobranza_nombre",
                schema: "prestamos",
                table: "estados_gestion_cobranza",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_cuota_nombre",
                schema: "prestamos",
                table: "estados_cuota",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_agenda_nombre",
                schema: "prestamos",
                table: "estados_agenda",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_clasificaciones_cliente_nombre",
                schema: "prestamos",
                table: "clasificaciones_cliente",
                column: "nombre",
                unique: true);
        }
    }
}
