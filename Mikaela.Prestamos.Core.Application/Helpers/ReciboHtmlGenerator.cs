using System.Globalization;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Application.Helpers
{
    public static class ReciboHtmlGenerator
    {
        public static readonly string DefaultTemplateHtml = DefaultReciboTemplate.Html;

        public static string Generar(ReciboPagoModeloDto modelo) =>
            RenderizarPlantilla(DefaultTemplateHtml, modelo);

        public static string RenderizarPlantilla(string plantilla, ReciboPagoModeloDto modelo)
        {
            var cultura = new CultureInfo("es-NI");
            var placeholders = BuildPlaceholderDictionary(modelo, cultura);
            var result = plantilla;

            foreach (var kvp in placeholders)
                result = result.Replace($"{{{{{kvp.Key}}}}}", kvp.Value);

            result = result.Replace("{{tabla_distribucion}}", GenerarTablaDistribucionHtml(modelo));

            return result;
        }

        private static Dictionary<string, string> BuildPlaceholderDictionary(ReciboPagoModeloDto modelo, CultureInfo cultura)
        {
            var simbolo = modelo.MonedaSimbolo;

            string CuotaAplicada() =>
                modelo.NumeroCuota.HasValue
                    ? $"Cuota #{modelo.NumeroCuota} — {modelo.MontoCuota:N2} (Capital {modelo.CapitalCuota:N2} + Interés {modelo.InteresCuota:N2})"
                    : "—";

            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["nombre_empresa"] = modelo.EmpresaNombre,
                ["slogan_empresa"] = modelo.EmpresaSlogan,
                ["numero_recibo"] = modelo.NumeroRecibo,
                ["numero_contrato"] = modelo.NumeroContrato,
                ["codigo_prestamo"] = modelo.CodigoPrestamo,
                ["tipo_prestamo"] = modelo.TipoPrestamoNombre,
                ["cliente_nombre"] = modelo.ClienteNombre,
                ["cliente_cedula"] = modelo.ClienteCedula,
                ["cliente_direccion"] = modelo.ClienteDireccion,
                ["fecha_pago"] = modelo.FechaPago.ToString("dd/MM/yyyy"),
                ["fecha_emision"] = modelo.FechaEmision.ToString("dd/MM/yyyy hh:mm tt", cultura),
                ["monto_pagado"] = $"{simbolo} {modelo.MontoPagado:N2}",
                ["metodo_pago"] = modelo.MetodoPagoNombre,
                ["banco"] = modelo.Banco ?? "—",
                ["numero_transaccion"] = modelo.NumeroTransaccion ?? "—",
                ["cuota_aplicada"] = CuotaAplicada(),
                ["saldo_pendiente"] = $"{simbolo} {modelo.SaldoPendiente:N2}",
                ["usuario_registra"] = modelo.UsuarioRegistra,
                ["notas"] = string.IsNullOrWhiteSpace(modelo.Notas)
                    ? ""
                    : $"<p style='margin-top: 15px;'><strong>Notas:</strong> {modelo.Notas}</p>",
                ["sello_anulado"] = modelo.EsAnulado
                    ? $"<div style='border: 3px solid #c62828; color: #c62828; text-align: center; padding: 8px; margin-bottom: 18px; font-weight: bold; letter-spacing: 4px;'>ANULADO — {modelo.MotivoAnulacion ?? "Sin motivo"}<br/>Anulado por {modelo.UsuarioAnula} el {modelo.FechaAnulacion:dd/MM/yyyy}</div>"
                    : "",
            };
        }

        public static string GenerarTablaDistribucionHtml(ReciboPagoModeloDto modelo)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("<table style='width: 100%; border-collapse: collapse;'>");
            sb.AppendLine("<thead><tr style='background-color: #f0f0f0;'><th style='padding: 6px 8px; text-align: left;'>Cuota</th><th style='padding: 6px 8px; text-align: right;'>Monto Aplicado</th><th style='padding: 6px 8px; text-align: left;'>Estado Anterior</th><th style='padding: 6px 8px; text-align: left;'>Estado Nuevo</th></tr></thead>");
            sb.AppendLine("<tbody>");

            if (modelo.Distribucion.Count == 0)
            {
                sb.AppendLine("<tr><td colspan='4' style='padding: 6px 8px; text-align: center; color: #888;'>Sin detalle de distribución</td></tr>");
            }

            foreach (var item in modelo.Distribucion)
            {
                sb.AppendLine($"<tr><td style='padding: 6px 8px; border-bottom: 1px solid #ddd;'>{item.NumeroCuota}</td><td style='padding: 6px 8px; border-bottom: 1px solid #ddd; text-align: right;'>{modelo.MonedaSimbolo} {item.MontoAplicado:N2}</td><td style='padding: 6px 8px; border-bottom: 1px solid #ddd;'>{item.EstadoAnterior}</td><td style='padding: 6px 8px; border-bottom: 1px solid #ddd;'>{item.EstadoNuevo}</td></tr>");
            }

            sb.AppendLine("</tbody>");
            sb.AppendLine("</table>");
            return sb.ToString();
        }
    }
}
