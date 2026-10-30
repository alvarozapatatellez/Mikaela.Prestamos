using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSolicitudAsalariado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "antiguedad_empleo_meses",
                schema: "prestamos",
                table: "solicitudes_credito",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "dia_cobro",
                schema: "prestamos",
                table: "solicitudes_credito",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "empleador",
                schema: "prestamos",
                table: "solicitudes_credito",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "es_asalariado",
                schema: "prestamos",
                table: "solicitudes_credito",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "puesto",
                schema: "prestamos",
                table: "solicitudes_credito",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "salario_mensual",
                schema: "prestamos",
                table: "solicitudes_credito",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "telefono_empleo",
                schema: "prestamos",
                table: "solicitudes_credito",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "antiguedad_empleo_meses",
                schema: "prestamos",
                table: "solicitudes_credito");

            migrationBuilder.DropColumn(
                name: "dia_cobro",
                schema: "prestamos",
                table: "solicitudes_credito");

            migrationBuilder.DropColumn(
                name: "empleador",
                schema: "prestamos",
                table: "solicitudes_credito");

            migrationBuilder.DropColumn(
                name: "es_asalariado",
                schema: "prestamos",
                table: "solicitudes_credito");

            migrationBuilder.DropColumn(
                name: "puesto",
                schema: "prestamos",
                table: "solicitudes_credito");

            migrationBuilder.DropColumn(
                name: "salario_mensual",
                schema: "prestamos",
                table: "solicitudes_credito");

            migrationBuilder.DropColumn(
                name: "telefono_empleo",
                schema: "prestamos",
                table: "solicitudes_credito");
        }
    }
}
