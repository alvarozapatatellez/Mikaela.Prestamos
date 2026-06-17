using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "prestamos");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "bitacora_cambios",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    entidad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    entidad_id = table.Column<string>(type: "text", nullable: false),
                    accion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    usuario_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    cambios = table.Column<string>(type: "text", nullable: true),
                    direccion_ip = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bitacora_cambios", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "clasificaciones_cliente",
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
                    table.PrimaryKey("pk_clasificaciones_cliente", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "condiciones_fiscales",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    tasa_porcentaje = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    aplica_desde = table.Column<DateOnly>(type: "date", nullable: true),
                    aplica_hasta = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_condiciones_fiscales", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "estados_agenda",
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
                    table.PrimaryKey("pk_estados_agenda", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "estados_cuota",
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
                    table.PrimaryKey("pk_estados_cuota", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "estados_gestion_cobranza",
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
                    table.PrimaryKey("pk_estados_gestion_cobranza", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "estados_prestamo",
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
                    table.PrimaryKey("pk_estados_prestamo", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "estados_ruta",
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
                    table.PrimaryKey("pk_estados_ruta", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "estados_solicitud",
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
                    table.PrimaryKey("pk_estados_solicitud", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "gestores_cobranza",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    auth_user_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    nombre_completo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    telefono = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gestores_cobranza", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "metodos_pago",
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
                    table.PrimaryKey("pk_metodos_pago", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "monedas",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    simbolo = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    es_base = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_monedas", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "parametros_generales",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clave = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    valor = table.Column<string>(type: "text", nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true),
                    modulo = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_parametros_generales", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipos_acceso",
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
                    table.PrimaryKey("pk_tipos_acceso", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipos_documento",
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
                    table.PrimaryKey("pk_tipos_documento", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipos_gestion",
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
                    table.PrimaryKey("pk_tipos_gestion", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipos_persona",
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
                    table.PrimaryKey("pk_tipos_persona", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipos_prestamo",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tasa_defecto = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    plazo_maximo_meses = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("pk_tipos_prestamo", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipos_visita",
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
                    table.PrimaryKey("pk_tipos_visita", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "rutas_visita",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    gestor_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    estado_ruta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gestor_cobranza_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rutas_visita", x => x.id);
                    table.ForeignKey(
                        name: "fk_rutas_visita_estados_ruta_estado_ruta_id",
                        column: x => x.estado_ruta_id,
                        principalSchema: "prestamos",
                        principalTable: "estados_ruta",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rutas_visita_gestores_cobranza_gestor_cobranza_id",
                        column: x => x.gestor_cobranza_id,
                        principalSchema: "prestamos",
                        principalTable: "gestores_cobranza",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "tipos_cambio",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    moneda_origen_id = table.Column<Guid>(type: "uuid", nullable: false),
                    moneda_destino_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tasa = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    fecha_inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    fecha_fin = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tipos_cambio", x => x.id);
                    table.ForeignKey(
                        name: "fk_tipos_cambio_monedas_moneda_destino_id",
                        column: x => x.moneda_destino_id,
                        principalSchema: "prestamos",
                        principalTable: "monedas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_tipos_cambio_monedas_moneda_origen_id",
                        column: x => x.moneda_origen_id,
                        principalSchema: "prestamos",
                        principalTable: "monedas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "registros_acceso",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    fecha_acceso = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    direccion_ip = table.Column<string>(type: "text", nullable: true),
                    tipo_acceso_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_registros_acceso", x => x.id);
                    table.ForeignKey(
                        name: "fk_registros_acceso_tipos_acceso_tipo_acceso_id",
                        column: x => x.tipo_acceso_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_acceso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "clientes",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre_completo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    numero_documento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    telefono = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    direccion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ubicacion = table.Column<Point>(type: "geometry (point, 4326)", nullable: true),
                    tipo_documento_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_persona_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clasificacion_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clientes", x => x.id);
                    table.ForeignKey(
                        name: "fk_clientes_clasificaciones_cliente_clasificacion_id",
                        column: x => x.clasificacion_id,
                        principalSchema: "prestamos",
                        principalTable: "clasificaciones_cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_clientes_tipos_documento_tipo_documento_id",
                        column: x => x.tipo_documento_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_documento",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_clientes_tipos_persona_tipo_persona_id",
                        column: x => x.tipo_persona_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_persona",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "solicitudes_prestamo",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_prestamo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    monto_solicitado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    plazo_meses = table.Column<int>(type: "integer", nullable: false),
                    tasa_interes = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true),
                    moneda_id = table.Column<Guid>(type: "uuid", nullable: false),
                    estado_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ubicacion = table.Column<Point>(type: "geometry (point, 4326)", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_solicitudes_prestamo", x => x.id);
                    table.ForeignKey(
                        name: "fk_solicitudes_prestamo_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalSchema: "prestamos",
                        principalTable: "clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_solicitudes_prestamo_estados_solicitud_estado_id",
                        column: x => x.estado_id,
                        principalSchema: "prestamos",
                        principalTable: "estados_solicitud",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_solicitudes_prestamo_monedas_moneda_id",
                        column: x => x.moneda_id,
                        principalSchema: "prestamos",
                        principalTable: "monedas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_solicitudes_prestamo_tipos_prestamo_tipo_prestamo_id",
                        column: x => x.tipo_prestamo_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_prestamo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "prestamos",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    solicitud_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_prestamo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    monto_aprobado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    tasa_interes = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    plazo_meses = table.Column<int>(type: "integer", nullable: false),
                    fecha_desembolso = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    moneda_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fecha_vencimiento = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    saldo_pendiente = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    saldo_capital = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    estado_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_prestamos", x => x.id);
                    table.ForeignKey(
                        name: "fk_prestamos_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalSchema: "prestamos",
                        principalTable: "clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_prestamos_estados_prestamo_estado_id",
                        column: x => x.estado_id,
                        principalSchema: "prestamos",
                        principalTable: "estados_prestamo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_prestamos_monedas_moneda_id",
                        column: x => x.moneda_id,
                        principalSchema: "prestamos",
                        principalTable: "monedas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_prestamos_solicitudes_prestamo_solicitud_id",
                        column: x => x.solicitud_id,
                        principalSchema: "prestamos",
                        principalTable: "solicitudes_prestamo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_prestamos_tipos_prestamo_tipo_prestamo_id",
                        column: x => x.tipo_prestamo_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_prestamo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "contratos",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    prestamo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_contrato = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    fecha_firma = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    contenido_html = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contratos", x => x.id);
                    table.ForeignKey(
                        name: "fk_contratos_prestamos_prestamo_id",
                        column: x => x.prestamo_id,
                        principalSchema: "prestamos",
                        principalTable: "prestamos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "gestiones_cobranza",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    prestamo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gestor_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    gestor_nombre = table.Column<string>(type: "text", nullable: true),
                    gestor_cobranza_id = table.Column<Guid>(type: "uuid", nullable: true),
                    estado_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fecha_asignacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    notas = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gestiones_cobranza", x => x.id);
                    table.ForeignKey(
                        name: "fk_gestiones_cobranza_estados_gestion_cobranza_estado_id",
                        column: x => x.estado_id,
                        principalSchema: "prestamos",
                        principalTable: "estados_gestion_cobranza",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_gestiones_cobranza_gestores_cobranza_gestor_cobranza_id",
                        column: x => x.gestor_cobranza_id,
                        principalSchema: "prestamos",
                        principalTable: "gestores_cobranza",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_gestiones_cobranza_prestamos_prestamo_id",
                        column: x => x.prestamo_id,
                        principalSchema: "prestamos",
                        principalTable: "prestamos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "planes_pago",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    prestamo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_cuota = table.Column<int>(type: "integer", nullable: false),
                    fecha_vencimiento = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    monto_cuota = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    capital = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    interes = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    saldo_restante = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    estado_cuota_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_planes_pago", x => x.id);
                    table.ForeignKey(
                        name: "fk_planes_pago_estados_cuota_estado_cuota_id",
                        column: x => x.estado_cuota_id,
                        principalSchema: "prestamos",
                        principalTable: "estados_cuota",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_planes_pago_prestamos_prestamo_id",
                        column: x => x.prestamo_id,
                        principalSchema: "prestamos",
                        principalTable: "prestamos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "firmas_digitales",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contrato_id = table.Column<Guid>(type: "uuid", nullable: false),
                    persona_nombre = table.Column<string>(type: "text", nullable: false),
                    rol = table.Column<string>(type: "text", nullable: false),
                    imagen_base64 = table.Column<string>(type: "text", nullable: false),
                    fecha_firma = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_firmas_digitales", x => x.id);
                    table.ForeignKey(
                        name: "fk_firmas_digitales_contratos_contrato_id",
                        column: x => x.contrato_id,
                        principalSchema: "prestamos",
                        principalTable: "contratos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "agendas_gestion",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    gestion_cobranza_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ruta_visita_id = table.Column<Guid>(type: "uuid", nullable: true),
                    gestor_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    fecha_programada = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fecha_realizada = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    fecha_inicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    fecha_fin = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    direccion_visita = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    confirmada = table.Column<bool>(type: "boolean", nullable: false),
                    tipo_visita_id = table.Column<Guid>(type: "uuid", nullable: false),
                    estado_agenda_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ubicacion_inicio = table.Column<Point>(type: "geometry (point, 4326)", nullable: true),
                    ubicacion_fin = table.Column<Point>(type: "geometry (point, 4326)", nullable: true),
                    notas = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_agendas_gestion", x => x.id);
                    table.ForeignKey(
                        name: "fk_agendas_gestion_estados_agenda_estado_agenda_id",
                        column: x => x.estado_agenda_id,
                        principalSchema: "prestamos",
                        principalTable: "estados_agenda",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_agendas_gestion_gestiones_cobranza_gestion_cobranza_id",
                        column: x => x.gestion_cobranza_id,
                        principalSchema: "prestamos",
                        principalTable: "gestiones_cobranza",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_agendas_gestion_rutas_visita_ruta_visita_id",
                        column: x => x.ruta_visita_id,
                        principalSchema: "prestamos",
                        principalTable: "rutas_visita",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_agendas_gestion_tipos_visita_tipo_visita_id",
                        column: x => x.tipo_visita_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_visita",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "registros_gestion",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    gestion_cobranza_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_gestion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fecha_gestion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    resultado = table.Column<string>(type: "text", nullable: true),
                    notas = table.Column<string>(type: "text", nullable: true),
                    persona_contacto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    firma_base64 = table.Column<string>(type: "text", nullable: true),
                    evidencia_fotografica = table.Column<string>(type: "text", nullable: true),
                    ubicacion = table.Column<Point>(type: "geometry (point, 4326)", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_registros_gestion", x => x.id);
                    table.ForeignKey(
                        name: "fk_registros_gestion_gestiones_cobranza_gestion_cobranza_id",
                        column: x => x.gestion_cobranza_id,
                        principalSchema: "prestamos",
                        principalTable: "gestiones_cobranza",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_registros_gestion_tipos_gestion_tipo_gestion_id",
                        column: x => x.tipo_gestion_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_gestion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pagos",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    prestamo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_pago_id = table.Column<Guid>(type: "uuid", nullable: true),
                    monto_pagado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    moneda_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fecha_pago = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    metodo_pago_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_transaccion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    banco = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    evidencia_url = table.Column<string>(type: "text", nullable: true),
                    notas = table.Column<string>(type: "text", nullable: true),
                    usuario_registra = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pagos", x => x.id);
                    table.ForeignKey(
                        name: "fk_pagos_metodos_pago_metodo_pago_id",
                        column: x => x.metodo_pago_id,
                        principalSchema: "prestamos",
                        principalTable: "metodos_pago",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pagos_monedas_moneda_id",
                        column: x => x.moneda_id,
                        principalSchema: "prestamos",
                        principalTable: "monedas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pagos_planes_pago_plan_pago_id",
                        column: x => x.plan_pago_id,
                        principalSchema: "prestamos",
                        principalTable: "planes_pago",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_pagos_prestamos_prestamo_id",
                        column: x => x.prestamo_id,
                        principalSchema: "prestamos",
                        principalTable: "prestamos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_agendas_gestion_estado_agenda_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "estado_agenda_id");

            migrationBuilder.CreateIndex(
                name: "ix_agendas_gestion_gestion_cobranza_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "gestion_cobranza_id");

            migrationBuilder.CreateIndex(
                name: "ix_agendas_gestion_ruta_visita_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "ruta_visita_id");

            migrationBuilder.CreateIndex(
                name: "ix_agendas_gestion_tenant_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_agendas_gestion_tipo_visita_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "tipo_visita_id");

            migrationBuilder.CreateIndex(
                name: "ix_bitacora_cambios_tenant_id",
                schema: "prestamos",
                table: "bitacora_cambios",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_clasificaciones_cliente_nombre",
                schema: "prestamos",
                table: "clasificaciones_cliente",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_clientes_clasificacion_id",
                schema: "prestamos",
                table: "clientes",
                column: "clasificacion_id");

            migrationBuilder.CreateIndex(
                name: "ix_clientes_tenant_id",
                schema: "prestamos",
                table: "clientes",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_clientes_tipo_documento_id_numero_documento",
                schema: "prestamos",
                table: "clientes",
                columns: new[] { "tipo_documento_id", "numero_documento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_clientes_tipo_persona_id",
                schema: "prestamos",
                table: "clientes",
                column: "tipo_persona_id");

            migrationBuilder.CreateIndex(
                name: "ix_condiciones_fiscales_tenant_id",
                schema: "prestamos",
                table: "condiciones_fiscales",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_contratos_prestamo_id",
                schema: "prestamos",
                table: "contratos",
                column: "prestamo_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_contratos_tenant_id",
                schema: "prestamos",
                table: "contratos",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_estados_agenda_nombre",
                schema: "prestamos",
                table: "estados_agenda",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_cuota_nombre",
                schema: "prestamos",
                table: "estados_cuota",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_gestion_cobranza_nombre",
                schema: "prestamos",
                table: "estados_gestion_cobranza",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_prestamo_nombre",
                schema: "prestamos",
                table: "estados_prestamo",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_ruta_nombre",
                schema: "prestamos",
                table: "estados_ruta",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_estados_solicitud_nombre",
                schema: "prestamos",
                table: "estados_solicitud",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_firmas_digitales_contrato_id",
                schema: "prestamos",
                table: "firmas_digitales",
                column: "contrato_id");

            migrationBuilder.CreateIndex(
                name: "ix_firmas_digitales_tenant_id",
                schema: "prestamos",
                table: "firmas_digitales",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_gestiones_cobranza_estado_id",
                schema: "prestamos",
                table: "gestiones_cobranza",
                column: "estado_id");

            migrationBuilder.CreateIndex(
                name: "ix_gestiones_cobranza_gestor_cobranza_id",
                schema: "prestamos",
                table: "gestiones_cobranza",
                column: "gestor_cobranza_id");

            migrationBuilder.CreateIndex(
                name: "ix_gestiones_cobranza_prestamo_id",
                schema: "prestamos",
                table: "gestiones_cobranza",
                column: "prestamo_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_gestiones_cobranza_tenant_id",
                schema: "prestamos",
                table: "gestiones_cobranza",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_gestores_cobranza_auth_user_id",
                schema: "prestamos",
                table: "gestores_cobranza",
                column: "auth_user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_gestores_cobranza_tenant_id",
                schema: "prestamos",
                table: "gestores_cobranza",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_metodos_pago_nombre",
                schema: "prestamos",
                table: "metodos_pago",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_monedas_codigo",
                schema: "prestamos",
                table: "monedas",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pagos_metodo_pago_id",
                schema: "prestamos",
                table: "pagos",
                column: "metodo_pago_id");

            migrationBuilder.CreateIndex(
                name: "ix_pagos_moneda_id",
                schema: "prestamos",
                table: "pagos",
                column: "moneda_id");

            migrationBuilder.CreateIndex(
                name: "ix_pagos_plan_pago_id",
                schema: "prestamos",
                table: "pagos",
                column: "plan_pago_id");

            migrationBuilder.CreateIndex(
                name: "ix_pagos_prestamo_id",
                schema: "prestamos",
                table: "pagos",
                column: "prestamo_id");

            migrationBuilder.CreateIndex(
                name: "ix_pagos_tenant_id",
                schema: "prestamos",
                table: "pagos",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_parametros_generales_clave",
                schema: "prestamos",
                table: "parametros_generales",
                column: "clave",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_parametros_generales_tenant_id",
                schema: "prestamos",
                table: "parametros_generales",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_planes_pago_estado_cuota_id",
                schema: "prestamos",
                table: "planes_pago",
                column: "estado_cuota_id");

            migrationBuilder.CreateIndex(
                name: "ix_planes_pago_prestamo_id",
                schema: "prestamos",
                table: "planes_pago",
                column: "prestamo_id");

            migrationBuilder.CreateIndex(
                name: "ix_planes_pago_tenant_id",
                schema: "prestamos",
                table: "planes_pago",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_cliente_id",
                schema: "prestamos",
                table: "prestamos",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_estado_id",
                schema: "prestamos",
                table: "prestamos",
                column: "estado_id");

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_moneda_id",
                schema: "prestamos",
                table: "prestamos",
                column: "moneda_id");

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_solicitud_id",
                schema: "prestamos",
                table: "prestamos",
                column: "solicitud_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_tenant_id",
                schema: "prestamos",
                table: "prestamos",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_tipo_prestamo_id",
                schema: "prestamos",
                table: "prestamos",
                column: "tipo_prestamo_id");

            migrationBuilder.CreateIndex(
                name: "ix_registros_acceso_tenant_id",
                schema: "prestamos",
                table: "registros_acceso",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_registros_acceso_tipo_acceso_id",
                schema: "prestamos",
                table: "registros_acceso",
                column: "tipo_acceso_id");

            migrationBuilder.CreateIndex(
                name: "ix_registros_gestion_gestion_cobranza_id",
                schema: "prestamos",
                table: "registros_gestion",
                column: "gestion_cobranza_id");

            migrationBuilder.CreateIndex(
                name: "ix_registros_gestion_tenant_id",
                schema: "prestamos",
                table: "registros_gestion",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_registros_gestion_tipo_gestion_id",
                schema: "prestamos",
                table: "registros_gestion",
                column: "tipo_gestion_id");

            migrationBuilder.CreateIndex(
                name: "ix_rutas_visita_estado_ruta_id",
                schema: "prestamos",
                table: "rutas_visita",
                column: "estado_ruta_id");

            migrationBuilder.CreateIndex(
                name: "ix_rutas_visita_gestor_cobranza_id",
                schema: "prestamos",
                table: "rutas_visita",
                column: "gestor_cobranza_id");

            migrationBuilder.CreateIndex(
                name: "ix_rutas_visita_tenant_id",
                schema: "prestamos",
                table: "rutas_visita",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_prestamo_cliente_id",
                schema: "prestamos",
                table: "solicitudes_prestamo",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_prestamo_estado_id",
                schema: "prestamos",
                table: "solicitudes_prestamo",
                column: "estado_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_prestamo_moneda_id",
                schema: "prestamos",
                table: "solicitudes_prestamo",
                column: "moneda_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_prestamo_tenant_id",
                schema: "prestamos",
                table: "solicitudes_prestamo",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_prestamo_tipo_prestamo_id",
                schema: "prestamos",
                table: "solicitudes_prestamo",
                column: "tipo_prestamo_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_acceso_nombre",
                schema: "prestamos",
                table: "tipos_acceso",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_cambio_moneda_destino_id",
                schema: "prestamos",
                table: "tipos_cambio",
                column: "moneda_destino_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_cambio_moneda_origen_id",
                schema: "prestamos",
                table: "tipos_cambio",
                column: "moneda_origen_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_cambio_tenant_id",
                schema: "prestamos",
                table: "tipos_cambio",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_tipos_documento_nombre",
                schema: "prestamos",
                table: "tipos_documento",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_gestion_nombre",
                schema: "prestamos",
                table: "tipos_gestion",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_persona_nombre",
                schema: "prestamos",
                table: "tipos_persona",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_prestamo_nombre",
                schema: "prestamos",
                table: "tipos_prestamo",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipos_visita_nombre",
                schema: "prestamos",
                table: "tipos_visita",
                column: "nombre",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agendas_gestion",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "bitacora_cambios",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "condiciones_fiscales",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "firmas_digitales",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "pagos",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "parametros_generales",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "registros_acceso",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "registros_gestion",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_cambio",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_agenda",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "rutas_visita",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_visita",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "contratos",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "metodos_pago",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "planes_pago",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_acceso",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "gestiones_cobranza",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_gestion",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_ruta",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_cuota",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_gestion_cobranza",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "gestores_cobranza",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "prestamos",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_prestamo",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "solicitudes_prestamo",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "clientes",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_solicitud",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "monedas",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_prestamo",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "clasificaciones_cliente",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_documento",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_persona",
                schema: "prestamos");
        }
    }
}
