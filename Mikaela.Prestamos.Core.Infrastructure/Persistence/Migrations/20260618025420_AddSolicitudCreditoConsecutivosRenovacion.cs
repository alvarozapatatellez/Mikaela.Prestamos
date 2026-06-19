using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSolicitudCreditoConsecutivosRenovacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "solicitud_id",
                schema: "prestamos",
                table: "prestamos",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "prestamo_anterior_id",
                schema: "prestamos",
                table: "prestamos",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "solicitud_credito_id",
                schema: "prestamos",
                table: "prestamos",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "tipo_cuota_id",
                schema: "prestamos",
                table: "prestamos",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "consecutivos",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    prefijo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    sufijo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    longitud = table.Column<int>(type: "integer", nullable: false),
                    valor_actual = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consecutivos", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "reglas_negocio_clasificacion",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clasificacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    categoria = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    clave = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    valor = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reglas_negocio_clasificacion", x => x.id);
                    table.ForeignKey(
                        name: "fk_reglas_negocio_clasificacion_clasificaciones_cliente_clasif",
                        column: x => x.clasificacion_id,
                        principalSchema: "prestamos",
                        principalTable: "clasificaciones_cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tipos_cuota",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tipos_cuota", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "solicitudes_credito",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo_solicitud = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    tipo_operacion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: true),
                    prestamo_id = table.Column<Guid>(type: "uuid", nullable: true),
                    nombre_solicitante = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    tipo_documento_id = table.Column<Guid>(type: "uuid", nullable: true),
                    numero_documento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    direccion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    telefono = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    estado_civil = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    tiempo_residencia = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    nombre_conyugue = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    telefono_conyugue = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    tiene_negocio = table.Column<bool>(type: "boolean", nullable: false),
                    nombre_negocio = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    antiguedad_negocio_meses = table.Column<int>(type: "integer", nullable: true),
                    direccion_negocio = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    telefono_negocio = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ubicacion_negocio = table.Column<Point>(type: "geometry (point, 4326)", nullable: true),
                    monto_solicitado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    tipo_cuota_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plazo = table.Column<int>(type: "integer", nullable: false),
                    tasa_interes = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    moneda_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_prestamo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    estado_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gestor_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    firma_base64 = table.Column<string>(type: "text", nullable: true),
                    monto_aprobado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    tipo_cuota_aprobado_id = table.Column<Guid>(type: "uuid", nullable: true),
                    plazo_aprobado = table.Column<int>(type: "integer", nullable: true),
                    tasa_interes_aprobada = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    fecha_aprobacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    aprobado_por = table.Column<string>(type: "text", nullable: true),
                    motivo_rechazo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_solicitudes_credito", x => x.id);
                    table.ForeignKey(
                        name: "fk_solicitudes_credito_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalSchema: "prestamos",
                        principalTable: "clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_solicitudes_credito_estados_solicitud_estado_id",
                        column: x => x.estado_id,
                        principalSchema: "prestamos",
                        principalTable: "estados_solicitud",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_solicitudes_credito_monedas_moneda_id",
                        column: x => x.moneda_id,
                        principalSchema: "prestamos",
                        principalTable: "monedas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_solicitudes_credito_tipos_cuota_tipo_cuota_aprobado_id",
                        column: x => x.tipo_cuota_aprobado_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_cuota",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_solicitudes_credito_tipos_cuota_tipo_cuota_id",
                        column: x => x.tipo_cuota_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_cuota",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_solicitudes_credito_tipos_documento_tipo_documento_id",
                        column: x => x.tipo_documento_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_documento",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_solicitudes_credito_tipos_prestamo_tipo_prestamo_id",
                        column: x => x.tipo_prestamo_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_prestamo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_prestamo_anterior_id",
                schema: "prestamos",
                table: "prestamos",
                column: "prestamo_anterior_id");

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_solicitud_credito_id",
                schema: "prestamos",
                table: "prestamos",
                column: "solicitud_credito_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_tipo_cuota_id",
                schema: "prestamos",
                table: "prestamos",
                column: "tipo_cuota_id");

            migrationBuilder.CreateIndex(
                name: "ix_consecutivos_tenant_id",
                schema: "prestamos",
                table: "consecutivos",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_consecutivos_tenant_id_codigo",
                schema: "prestamos",
                table: "consecutivos",
                columns: new[] { "tenant_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_reglas_negocio_clasificacion_clasificacion_id",
                schema: "prestamos",
                table: "reglas_negocio_clasificacion",
                column: "clasificacion_id");

            migrationBuilder.CreateIndex(
                name: "ix_reglas_negocio_clasificacion_tenant_id",
                schema: "prestamos",
                table: "reglas_negocio_clasificacion",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_reglas_negocio_clasificacion_tenant_id_clasificacion_id_cat",
                schema: "prestamos",
                table: "reglas_negocio_clasificacion",
                columns: new[] { "tenant_id", "clasificacion_id", "categoria", "clave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_credito_cliente_id",
                schema: "prestamos",
                table: "solicitudes_credito",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_credito_codigo_solicitud",
                schema: "prestamos",
                table: "solicitudes_credito",
                column: "codigo_solicitud",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_credito_estado_id",
                schema: "prestamos",
                table: "solicitudes_credito",
                column: "estado_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_credito_moneda_id",
                schema: "prestamos",
                table: "solicitudes_credito",
                column: "moneda_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_credito_tenant_id",
                schema: "prestamos",
                table: "solicitudes_credito",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_credito_tipo_cuota_aprobado_id",
                schema: "prestamos",
                table: "solicitudes_credito",
                column: "tipo_cuota_aprobado_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_credito_tipo_cuota_id",
                schema: "prestamos",
                table: "solicitudes_credito",
                column: "tipo_cuota_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_credito_tipo_documento_id",
                schema: "prestamos",
                table: "solicitudes_credito",
                column: "tipo_documento_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_credito_tipo_prestamo_id",
                schema: "prestamos",
                table: "solicitudes_credito",
                column: "tipo_prestamo_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_cuota_nombre",
                schema: "prestamos",
                table: "tipos_cuota",
                column: "nombre",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_prestamos_prestamos_prestamo_anterior_id",
                schema: "prestamos",
                table: "prestamos",
                column: "prestamo_anterior_id",
                principalSchema: "prestamos",
                principalTable: "prestamos",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_prestamos_solicitudes_credito_solicitud_credito_id",
                schema: "prestamos",
                table: "prestamos",
                column: "solicitud_credito_id",
                principalSchema: "prestamos",
                principalTable: "solicitudes_credito",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_prestamos_tipos_cuota_tipo_cuota_id",
                schema: "prestamos",
                table: "prestamos",
                column: "tipo_cuota_id",
                principalSchema: "prestamos",
                principalTable: "tipos_cuota",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_prestamos_prestamos_prestamo_anterior_id",
                schema: "prestamos",
                table: "prestamos");

            migrationBuilder.DropForeignKey(
                name: "fk_prestamos_solicitudes_credito_solicitud_credito_id",
                schema: "prestamos",
                table: "prestamos");

            migrationBuilder.DropForeignKey(
                name: "fk_prestamos_tipos_cuota_tipo_cuota_id",
                schema: "prestamos",
                table: "prestamos");

            migrationBuilder.DropTable(
                name: "consecutivos",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "reglas_negocio_clasificacion",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "solicitudes_credito",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_cuota",
                schema: "prestamos");

            migrationBuilder.DropIndex(
                name: "ix_prestamos_prestamo_anterior_id",
                schema: "prestamos",
                table: "prestamos");

            migrationBuilder.DropIndex(
                name: "ix_prestamos_solicitud_credito_id",
                schema: "prestamos",
                table: "prestamos");

            migrationBuilder.DropIndex(
                name: "ix_prestamos_tipo_cuota_id",
                schema: "prestamos",
                table: "prestamos");

            migrationBuilder.DropColumn(
                name: "prestamo_anterior_id",
                schema: "prestamos",
                table: "prestamos");

            migrationBuilder.DropColumn(
                name: "solicitud_credito_id",
                schema: "prestamos",
                table: "prestamos");

            migrationBuilder.DropColumn(
                name: "tipo_cuota_id",
                schema: "prestamos",
                table: "prestamos");

            migrationBuilder.AlterColumn<Guid>(
                name: "solicitud_id",
                schema: "prestamos",
                table: "prestamos",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
