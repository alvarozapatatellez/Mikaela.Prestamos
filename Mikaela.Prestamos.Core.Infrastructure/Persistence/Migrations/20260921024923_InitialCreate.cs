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
                name: "cierres_diarios",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    gestor_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    fecha_cierre = table.Column<DateTime>(type: "date", nullable: false),
                    monto_recaudado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    monto_prestado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    diferencia = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    cantidad_cobros = table.Column<int>(type: "integer", nullable: false),
                    cantidad_gestiones = table.Column<int>(type: "integer", nullable: false),
                    cantidad_solicitudes = table.Column<int>(type: "integer", nullable: false),
                    cantidad_captaciones = table.Column<int>(type: "integer", nullable: false),
                    cantidad_desembolsos = table.Column<int>(type: "integer", nullable: false),
                    observaciones = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cierres_diarios", x => x.id);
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                name: "consecutivos",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    entidad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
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
                name: "contrato_templates",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    tipo_contrato = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    tipo_plantilla = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    modulo_aplicacion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    contenido_plantilla = table.Column<string>(type: "text", nullable: false),
                    esta_activa = table.Column<bool>(type: "boolean", nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contrato_templates", x => x.id);
                });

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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_estados_cuota", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "estados_gestion_cliente",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_estados_gestion_cliente", x => x.id);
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                name: "notificaciones",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    auth_user_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    tipo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    titulo = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    mensaje = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    entidad_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    leida = table.Column<bool>(type: "boolean", nullable: false),
                    fecha_lectura = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notificaciones", x => x.id);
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
                    es_sistema = table.Column<bool>(type: "boolean", nullable: false),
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
                name: "supervisores",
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
                    table.PrimaryKey("pk_supervisores", x => x.id);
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tipos_acceso", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tipos_cuota",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    dias_periodo = table.Column<int>(type: "integer", nullable: false),
                    periodos_por_anio = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tipos_cuota", x => x.id);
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    activa_para_visita = table.Column<bool>(type: "boolean", nullable: false),
                    tipo_accion = table.Column<int>(type: "integer", nullable: false),
                    activa_desde = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    activa_hasta = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tipos_visita", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "user_supervision_assignments",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    supervisor_auth_user_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    subordinate_auth_user_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    fecha_asignacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_supervision_assignments", x => x.id);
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
                name: "rutas_visita",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    gestor_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    estado_ruta_id = table.Column<Guid>(type: "uuid", nullable: false),
                    es_ruta_cobro_automatica = table.Column<bool>(type: "boolean", nullable: false),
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
                    radio_geocerca_mts = table.Column<int>(type: "integer", nullable: true),
                    tipo_documento_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_persona_id = table.Column<Guid>(type: "uuid", nullable: false),
                    es_nacional = table.Column<bool>(type: "boolean", nullable: false),
                    clasificacion_id = table.Column<Guid>(type: "uuid", nullable: true),
                    gestor_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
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
                    latitud = table.Column<double>(type: "double precision", nullable: true),
                    longitud = table.Column<double>(type: "double precision", nullable: true),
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
                    tipo_tasa = table.Column<int>(type: "integer", nullable: true),
                    metodo_interes = table.Column<int>(type: "integer", nullable: true),
                    frecuencia_pago = table.Column<int>(type: "integer", nullable: true),
                    dias_excluidos_json = table.Column<string>(type: "text", nullable: true),
                    dias_especificos_json = table.Column<string>(type: "text", nullable: true),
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
                    gestor_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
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
                name: "bienes_garantia",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    solicitud_credito_id = table.Column<Guid>(type: "uuid", nullable: false),
                    item = table.Column<int>(type: "integer", nullable: false),
                    ubicacion_garantia = table.Column<string>(type: "text", nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: false),
                    marca_modelo = table.Column<string>(type: "text", nullable: true),
                    valor_estimado = table.Column<decimal>(type: "numeric", nullable: false),
                    condicion = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bienes_garantia", x => x.id);
                    table.ForeignKey(
                        name: "fk_bienes_garantia_solicitudes_credito_solicitud_credito_id",
                        column: x => x.solicitud_credito_id,
                        principalSchema: "prestamos",
                        principalTable: "solicitudes_credito",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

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

            migrationBuilder.CreateTable(
                name: "prestamos",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    solicitud_id = table.Column<Guid>(type: "uuid", nullable: true),
                    solicitud_credito_id = table.Column<Guid>(type: "uuid", nullable: true),
                    prestamo_anterior_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_prestamo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_cuota_id = table.Column<Guid>(type: "uuid", nullable: true),
                    monto_aprobado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    tasa_interes = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    plazo_meses = table.Column<int>(type: "integer", nullable: false),
                    fecha_desembolso = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    moneda_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fecha_vencimiento = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    saldo_pendiente = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    saldo_capital = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    estado_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gestor_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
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
                        name: "fk_prestamos_prestamos_prestamo_anterior_id",
                        column: x => x.prestamo_anterior_id,
                        principalSchema: "prestamos",
                        principalTable: "prestamos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_prestamos_solicitudes_credito_solicitud_credito_id",
                        column: x => x.solicitud_credito_id,
                        principalSchema: "prestamos",
                        principalTable: "solicitudes_credito",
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
                        name: "fk_prestamos_tipos_cuota_tipo_cuota_id",
                        column: x => x.tipo_cuota_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_cuota",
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
                name: "gestiones_cliente",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prestamo_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tipo_gestion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    estado_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gestor_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    gestor_nombre = table.Column<string>(type: "text", nullable: true),
                    fecha_programada = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fecha_asignacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    fecha_ejecucion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    direccion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ubicacion = table.Column<Point>(type: "geometry (point, 4326)", nullable: true),
                    notas = table.Column<string>(type: "text", nullable: true),
                    prioridad = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gestiones_cliente", x => x.id);
                    table.ForeignKey(
                        name: "fk_gestiones_cliente_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalSchema: "prestamos",
                        principalTable: "clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_gestiones_cliente_estados_gestion_cliente_estado_id",
                        column: x => x.estado_id,
                        principalSchema: "prestamos",
                        principalTable: "estados_gestion_cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_gestiones_cliente_prestamos_prestamo_id",
                        column: x => x.prestamo_id,
                        principalSchema: "prestamos",
                        principalTable: "prestamos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_gestiones_cliente_tipos_gestion_tipo_gestion_id",
                        column: x => x.tipo_gestion_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_gestion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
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
                    gestion_cobranza_id = table.Column<Guid>(type: "uuid", nullable: true),
                    gestion_cliente_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    resultado = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    persona_contacto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    firma_base64 = table.Column<string>(type: "text", nullable: true),
                    evidencia_fotografica = table.Column<string>(type: "text", nullable: true),
                    dentro_geocerca = table.Column<bool>(type: "boolean", nullable: true),
                    distancia_geocerca_mts = table.Column<double>(type: "double precision", nullable: true),
                    registro_gestion_id = table.Column<Guid>(type: "uuid", nullable: true),
                    pago_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                        name: "fk_agendas_gestion_gestiones_cliente_gestion_cliente_id",
                        column: x => x.gestion_cliente_id,
                        principalSchema: "prestamos",
                        principalTable: "gestiones_cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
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
                    numero_recibo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    agenda_gestion_id = table.Column<Guid>(type: "uuid", nullable: true),
                    anulado = table.Column<bool>(type: "boolean", nullable: false),
                    fecha_anulacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    usuario_anula = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    motivo_anulacion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                        name: "fk_pagos_agendas_gestion_agenda_gestion_id",
                        column: x => x.agenda_gestion_id,
                        principalSchema: "prestamos",
                        principalTable: "agendas_gestion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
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

            migrationBuilder.CreateTable(
                name: "pagos_cuotas",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pago_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_pago_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_cuota = table.Column<int>(type: "integer", nullable: false),
                    monto_aplicado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    estado_anterior = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    estado_nuevo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    saldo_restante_anterior = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pagos_cuotas", x => x.id);
                    table.ForeignKey(
                        name: "fk_pagos_cuotas_pagos_pago_id",
                        column: x => x.pago_id,
                        principalSchema: "prestamos",
                        principalTable: "pagos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_pagos_cuotas_planes_pago_plan_pago_id",
                        column: x => x.plan_pago_id,
                        principalSchema: "prestamos",
                        principalTable: "planes_pago",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "registros_gestion",
                schema: "prestamos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    gestion_cobranza_id = table.Column<Guid>(type: "uuid", nullable: true),
                    gestion_cliente_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tipo_gestion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fecha_gestion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fecha_inicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    resultado = table.Column<string>(type: "text", nullable: true),
                    notas = table.Column<string>(type: "text", nullable: true),
                    persona_contacto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    firma_base64 = table.Column<string>(type: "text", nullable: true),
                    evidencia_fotografica = table.Column<string>(type: "text", nullable: true),
                    ubicacion = table.Column<Point>(type: "geometry (point, 4326)", nullable: true),
                    agenda_gestion_id = table.Column<Guid>(type: "uuid", nullable: true),
                    pago_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                        name: "fk_registros_gestion_agendas_gestion_agenda_gestion_id",
                        column: x => x.agenda_gestion_id,
                        principalSchema: "prestamos",
                        principalTable: "agendas_gestion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_registros_gestion_gestiones_cliente_gestion_cliente_id",
                        column: x => x.gestion_cliente_id,
                        principalSchema: "prestamos",
                        principalTable: "gestiones_cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_registros_gestion_gestiones_cobranza_gestion_cobranza_id",
                        column: x => x.gestion_cobranza_id,
                        principalSchema: "prestamos",
                        principalTable: "gestiones_cobranza",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_registros_gestion_pagos_pago_id",
                        column: x => x.pago_id,
                        principalSchema: "prestamos",
                        principalTable: "pagos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_registros_gestion_tipos_gestion_tipo_gestion_id",
                        column: x => x.tipo_gestion_id,
                        principalSchema: "prestamos",
                        principalTable: "tipos_gestion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_agendas_gestion_estado_agenda_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "estado_agenda_id");

            migrationBuilder.CreateIndex(
                name: "ix_agendas_gestion_gestion_cliente_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "gestion_cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_agendas_gestion_gestion_cobranza_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "gestion_cobranza_id");

            migrationBuilder.CreateIndex(
                name: "ix_agendas_gestion_pago_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "pago_id");

            migrationBuilder.CreateIndex(
                name: "ix_agendas_gestion_registro_gestion_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "registro_gestion_id",
                unique: true);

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
                name: "ix_bienes_garantia_solicitud_credito_id",
                schema: "prestamos",
                table: "bienes_garantia",
                column: "solicitud_credito_id");

            migrationBuilder.CreateIndex(
                name: "ix_bitacora_cambios_tenant_id",
                schema: "prestamos",
                table: "bitacora_cambios",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_cierres_diarios_tenant_id",
                schema: "prestamos",
                table: "cierres_diarios",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_cierres_diarios_tenant_id_gestor_id_fecha_cierre",
                schema: "prestamos",
                table: "cierres_diarios",
                columns: new[] { "tenant_id", "gestor_id", "fecha_cierre" },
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

            migrationBuilder.CreateIndex(
                name: "ix_clientes_clasificacion_id",
                schema: "prestamos",
                table: "clientes",
                column: "clasificacion_id");

            migrationBuilder.CreateIndex(
                name: "ix_clientes_gestor_id",
                schema: "prestamos",
                table: "clientes",
                column: "gestor_id");

            migrationBuilder.CreateIndex(
                name: "ix_clientes_tenant_id",
                schema: "prestamos",
                table: "clientes",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_clientes_tenant_id_tipo_documento_id_numero_documento",
                schema: "prestamos",
                table: "clientes",
                columns: new[] { "tenant_id", "tipo_documento_id", "numero_documento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_clientes_tipo_documento_id",
                schema: "prestamos",
                table: "clientes",
                column: "tipo_documento_id");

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
                name: "ix_consecutivos_tenant_id_entidad",
                schema: "prestamos",
                table: "consecutivos",
                columns: new[] { "tenant_id", "entidad" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_contrato_templates_tenant_id",
                schema: "prestamos",
                table: "contrato_templates",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_contrato_templates_tenant_id_tipo_contrato_nombre",
                schema: "prestamos",
                table: "contrato_templates",
                columns: new[] { "tenant_id", "tipo_contrato", "nombre" },
                unique: true);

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
                name: "ix_entidades_consecutivo_codigo",
                schema: "prestamos",
                table: "entidades_consecutivo",
                column: "codigo",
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
                name: "ix_estados_gestion_cliente_tenant_id",
                schema: "prestamos",
                table: "estados_gestion_cliente",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_estados_gestion_cliente_tenant_id_nombre",
                schema: "prestamos",
                table: "estados_gestion_cliente",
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
                name: "ix_gestiones_cliente_cliente_id",
                schema: "prestamos",
                table: "gestiones_cliente",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_gestiones_cliente_estado_id",
                schema: "prestamos",
                table: "gestiones_cliente",
                column: "estado_id");

            migrationBuilder.CreateIndex(
                name: "ix_gestiones_cliente_fecha_programada",
                schema: "prestamos",
                table: "gestiones_cliente",
                column: "fecha_programada");

            migrationBuilder.CreateIndex(
                name: "ix_gestiones_cliente_gestor_id",
                schema: "prestamos",
                table: "gestiones_cliente",
                column: "gestor_id");

            migrationBuilder.CreateIndex(
                name: "ix_gestiones_cliente_prestamo_id",
                schema: "prestamos",
                table: "gestiones_cliente",
                column: "prestamo_id");

            migrationBuilder.CreateIndex(
                name: "ix_gestiones_cliente_tenant_id",
                schema: "prestamos",
                table: "gestiones_cliente",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_gestiones_cliente_tipo_gestion_id",
                schema: "prestamos",
                table: "gestiones_cliente",
                column: "tipo_gestion_id");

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
                name: "ix_monedas_codigo",
                schema: "prestamos",
                table: "monedas",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_notificaciones_tenant_id",
                schema: "prestamos",
                table: "notificaciones",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_notificaciones_tenant_id_auth_user_id",
                schema: "prestamos",
                table: "notificaciones",
                columns: new[] { "tenant_id", "auth_user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_notificaciones_tenant_id_auth_user_id_tipo_entidad_id",
                schema: "prestamos",
                table: "notificaciones",
                columns: new[] { "tenant_id", "auth_user_id", "tipo", "entidad_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pagos_agenda_gestion_id",
                schema: "prestamos",
                table: "pagos",
                column: "agenda_gestion_id");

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
                name: "ix_pagos_cuotas_pago_id",
                schema: "prestamos",
                table: "pagos_cuotas",
                column: "pago_id");

            migrationBuilder.CreateIndex(
                name: "ix_pagos_cuotas_plan_pago_id",
                schema: "prestamos",
                table: "pagos_cuotas",
                column: "plan_pago_id");

            migrationBuilder.CreateIndex(
                name: "ix_pagos_cuotas_tenant_id",
                schema: "prestamos",
                table: "pagos_cuotas",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_parametros_generales_tenant_id",
                schema: "prestamos",
                table: "parametros_generales",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_parametros_generales_tenant_id_clave",
                schema: "prestamos",
                table: "parametros_generales",
                columns: new[] { "tenant_id", "clave" },
                unique: true);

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
                name: "ix_prestamos_gestor_id",
                schema: "prestamos",
                table: "prestamos",
                column: "gestor_id");

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_moneda_id",
                schema: "prestamos",
                table: "prestamos",
                column: "moneda_id");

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
                name: "ix_prestamos_tenant_id_codigo",
                schema: "prestamos",
                table: "prestamos",
                columns: new[] { "tenant_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_prestamos_tipo_cuota_id",
                schema: "prestamos",
                table: "prestamos",
                column: "tipo_cuota_id");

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
                name: "ix_registros_gestion_agenda_gestion_id",
                schema: "prestamos",
                table: "registros_gestion",
                column: "agenda_gestion_id");

            migrationBuilder.CreateIndex(
                name: "ix_registros_gestion_gestion_cliente_id",
                schema: "prestamos",
                table: "registros_gestion",
                column: "gestion_cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_registros_gestion_gestion_cobranza_id",
                schema: "prestamos",
                table: "registros_gestion",
                column: "gestion_cobranza_id");

            migrationBuilder.CreateIndex(
                name: "ix_registros_gestion_pago_id",
                schema: "prestamos",
                table: "registros_gestion",
                column: "pago_id");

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
                name: "ix_rutas_visita_es_ruta_cobro_automatica",
                schema: "prestamos",
                table: "rutas_visita",
                column: "es_ruta_cobro_automatica");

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
                name: "ix_solicitudes_documentos_solicitud_credito_id",
                schema: "prestamos",
                table: "solicitudes_documentos",
                column: "solicitud_credito_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitudes_documentos_tenant_id",
                schema: "prestamos",
                table: "solicitudes_documentos",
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
                name: "ix_solicitudes_prestamo_gestor_id",
                schema: "prestamos",
                table: "solicitudes_prestamo",
                column: "gestor_id");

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
                name: "ix_supervisores_auth_user_id",
                schema: "prestamos",
                table: "supervisores",
                column: "auth_user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_supervisores_tenant_id",
                schema: "prestamos",
                table: "supervisores",
                column: "tenant_id");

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
                name: "ix_user_supervision_assignments_subordinate_auth_user_id",
                schema: "prestamos",
                table: "user_supervision_assignments",
                column: "subordinate_auth_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_supervision_assignments_supervisor_auth_user_id",
                schema: "prestamos",
                table: "user_supervision_assignments",
                column: "supervisor_auth_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_supervision_assignments_supervisor_auth_user_id_subord",
                schema: "prestamos",
                table: "user_supervision_assignments",
                columns: new[] { "supervisor_auth_user_id", "subordinate_auth_user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_supervision_assignments_tenant_id",
                schema: "prestamos",
                table: "user_supervision_assignments",
                column: "tenant_id");

            migrationBuilder.AddForeignKey(
                name: "fk_agendas_gestion_pagos_pago_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "pago_id",
                principalSchema: "prestamos",
                principalTable: "pagos",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_agendas_gestion_registros_gestion_registro_gestion_id",
                schema: "prestamos",
                table: "agendas_gestion",
                column: "registro_gestion_id",
                principalSchema: "prestamos",
                principalTable: "registros_gestion",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_agendas_gestion_estados_agenda_estado_agenda_id",
                schema: "prestamos",
                table: "agendas_gestion");

            migrationBuilder.DropForeignKey(
                name: "fk_agendas_gestion_gestiones_cliente_gestion_cliente_id",
                schema: "prestamos",
                table: "agendas_gestion");

            migrationBuilder.DropForeignKey(
                name: "fk_registros_gestion_gestiones_cliente_gestion_cliente_id",
                schema: "prestamos",
                table: "registros_gestion");

            migrationBuilder.DropForeignKey(
                name: "fk_agendas_gestion_gestiones_cobranza_gestion_cobranza_id",
                schema: "prestamos",
                table: "agendas_gestion");

            migrationBuilder.DropForeignKey(
                name: "fk_registros_gestion_gestiones_cobranza_gestion_cobranza_id",
                schema: "prestamos",
                table: "registros_gestion");

            migrationBuilder.DropForeignKey(
                name: "fk_agendas_gestion_pagos_pago_id",
                schema: "prestamos",
                table: "agendas_gestion");

            migrationBuilder.DropForeignKey(
                name: "fk_registros_gestion_pagos_pago_id",
                schema: "prestamos",
                table: "registros_gestion");

            migrationBuilder.DropForeignKey(
                name: "fk_agendas_gestion_registros_gestion_registro_gestion_id",
                schema: "prestamos",
                table: "agendas_gestion");

            migrationBuilder.DropTable(
                name: "bienes_garantia",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "bitacora_cambios",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "cierres_diarios",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "condiciones_fiscales",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "consecutivos",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "contrato_templates",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "entidades_consecutivo",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "firmas_digitales",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "notificaciones",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "pagos_cuotas",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "parametros_generales",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "registros_acceso",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "reglas_negocio_clasificacion",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "solicitudes_documentos",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "supervisores",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_cambio",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "user_supervision_assignments",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "contratos",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_acceso",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_agenda",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "gestiones_cliente",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_gestion_cliente",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "gestiones_cobranza",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_gestion_cobranza",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "pagos",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "metodos_pago",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "planes_pago",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_cuota",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "prestamos",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_prestamo",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "solicitudes_credito",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "solicitudes_prestamo",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_cuota",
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

            migrationBuilder.DropTable(
                name: "registros_gestion",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "agendas_gestion",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_gestion",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "rutas_visita",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "tipos_visita",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "estados_ruta",
                schema: "prestamos");

            migrationBuilder.DropTable(
                name: "gestores_cobranza",
                schema: "prestamos");
        }
    }
}
