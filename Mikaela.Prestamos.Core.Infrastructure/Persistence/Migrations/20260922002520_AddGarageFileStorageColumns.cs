using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGarageFileStorageColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "object_key",
                schema: "prestamos",
                table: "solicitudes_documentos",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "public_url",
                schema: "prestamos",
                table: "solicitudes_documentos",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "firma_object_key",
                schema: "prestamos",
                table: "solicitudes_credito",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "firma_url",
                schema: "prestamos",
                table: "solicitudes_credito",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "evidencia_object_key",
                schema: "prestamos",
                table: "registros_gestion",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "evidencia_url",
                schema: "prestamos",
                table: "registros_gestion",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "firma_object_key",
                schema: "prestamos",
                table: "registros_gestion",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "firma_url",
                schema: "prestamos",
                table: "registros_gestion",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "evidencia_object_key",
                schema: "prestamos",
                table: "pagos",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "imagen_object_key",
                schema: "prestamos",
                table: "firmas_digitales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "imagen_url",
                schema: "prestamos",
                table: "firmas_digitales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "evidencia_object_key",
                schema: "prestamos",
                table: "agendas_gestion",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "evidencia_url",
                schema: "prestamos",
                table: "agendas_gestion",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "firma_object_key",
                schema: "prestamos",
                table: "agendas_gestion",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "firma_url",
                schema: "prestamos",
                table: "agendas_gestion",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "object_key",
                schema: "prestamos",
                table: "solicitudes_documentos");

            migrationBuilder.DropColumn(
                name: "public_url",
                schema: "prestamos",
                table: "solicitudes_documentos");

            migrationBuilder.DropColumn(
                name: "firma_object_key",
                schema: "prestamos",
                table: "solicitudes_credito");

            migrationBuilder.DropColumn(
                name: "firma_url",
                schema: "prestamos",
                table: "solicitudes_credito");

            migrationBuilder.DropColumn(
                name: "evidencia_object_key",
                schema: "prestamos",
                table: "registros_gestion");

            migrationBuilder.DropColumn(
                name: "evidencia_url",
                schema: "prestamos",
                table: "registros_gestion");

            migrationBuilder.DropColumn(
                name: "firma_object_key",
                schema: "prestamos",
                table: "registros_gestion");

            migrationBuilder.DropColumn(
                name: "firma_url",
                schema: "prestamos",
                table: "registros_gestion");

            migrationBuilder.DropColumn(
                name: "evidencia_object_key",
                schema: "prestamos",
                table: "pagos");

            migrationBuilder.DropColumn(
                name: "imagen_object_key",
                schema: "prestamos",
                table: "firmas_digitales");

            migrationBuilder.DropColumn(
                name: "imagen_url",
                schema: "prestamos",
                table: "firmas_digitales");

            migrationBuilder.DropColumn(
                name: "evidencia_object_key",
                schema: "prestamos",
                table: "agendas_gestion");

            migrationBuilder.DropColumn(
                name: "evidencia_url",
                schema: "prestamos",
                table: "agendas_gestion");

            migrationBuilder.DropColumn(
                name: "firma_object_key",
                schema: "prestamos",
                table: "agendas_gestion");

            migrationBuilder.DropColumn(
                name: "firma_url",
                schema: "prestamos",
                table: "agendas_gestion");
        }
    }
}
