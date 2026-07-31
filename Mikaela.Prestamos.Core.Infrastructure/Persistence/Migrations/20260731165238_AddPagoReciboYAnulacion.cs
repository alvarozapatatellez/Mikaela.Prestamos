using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPagoReciboYAnulacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "anulado",
                schema: "prestamos",
                table: "pagos",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "fecha_anulacion",
                schema: "prestamos",
                table: "pagos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motivo_anulacion",
                schema: "prestamos",
                table: "pagos",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "numero_recibo",
                schema: "prestamos",
                table: "pagos",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "usuario_anula",
                schema: "prestamos",
                table: "pagos",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pagos_cuotas",
                schema: "prestamos");

            migrationBuilder.DropColumn(
                name: "anulado",
                schema: "prestamos",
                table: "pagos");

            migrationBuilder.DropColumn(
                name: "fecha_anulacion",
                schema: "prestamos",
                table: "pagos");

            migrationBuilder.DropColumn(
                name: "motivo_anulacion",
                schema: "prestamos",
                table: "pagos");

            migrationBuilder.DropColumn(
                name: "numero_recibo",
                schema: "prestamos",
                table: "pagos");

            migrationBuilder.DropColumn(
                name: "usuario_anula",
                schema: "prestamos",
                table: "pagos");
        }
    }
}
