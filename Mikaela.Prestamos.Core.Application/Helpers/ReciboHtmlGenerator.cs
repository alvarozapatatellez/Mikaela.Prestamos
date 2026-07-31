using System.Globalization;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Helpers
{
    public static class ReciboHtmlGenerator
    {
        public static readonly string DefaultTemplateHtml =
"""
<div style='font-family: Arial, sans-serif; font-size: 11pt; line-height: 1.6; max-width: 700px; margin: 0 auto;'>

<div style='text-align: center; margin-bottom: 25px; border-bottom: 3px solid #1565c0; padding-bottom: 15px;'>
<h1 style='margin: 0; font-size: 17pt; color: #1565c0;'>{{nombre_empresa}}</h1>
<p style='margin: 4px 0 0; font-size: 10pt; color: #666; font-style: italic;'>{{slogan_empresa}}</p>
</div>

<h2 style='text-align: center; font-size: 15pt; letter-spacing: 3px; color: #333; text-transform: uppercase; margin: 0 0 20px;'>
RECIBO DE PAGO
</h2>

{{sello_anulado}}

<table style='width: 100%; border-collapse: collapse; margin-bottom: 20px;'>
<tr>
<td style='padding: 4px 0;'><strong>No. Recibo:</strong> {{numero_recibo}}</td>
<td style='padding: 4px 0; text-align: right;'><strong>Fecha:</strong> {{fecha_pago}}</td>
</tr>
<tr>
<td style='padding: 4px 0;'><strong>Cliente:</strong> {{cliente_nombre}}</td>
<td style='padding: 4px 0; text-align: right;'><strong>Cédula:</strong> {{cliente_cedula}}</td>
</tr>
<tr>
<td style='padding: 4px 0;'><strong>Dirección:</strong> {{cliente_direccion}}</td>
<td style='padding: 4px 0; text-align: right;'><strong>No. Préstamo:</strong> {{codigo_prestamo}}</td>
</tr>
<tr>
<td style='padding: 4px 0;'><strong>Contrato:</strong> {{numero_contrato}}</td>
<td style='padding: 4px 0; text-align: right;'><strong>Producto:</strong> {{tipo_prestamo}}</td>
</tr>
</table>

<table style='width: 100%; border-collapse: collapse; margin-bottom: 20px;'>
<thead>
<tr style='background-color: #1565c0; color: white;'>
<th style='padding: 8px; text-align: left;'>Descripción</th>
<th style='padding: 8px; text-align: right;'>Detalle</th>
</tr>
</thead>
<tbody>
<tr><td style='padding: 6px 8px; border-bottom: 1px solid #ddd;'>Monto recibido</td><td style='padding: 6px 8px; border-bottom: 1px solid #ddd; text-align: right; font-weight: bold;'>{{monto_pagado}}</td></tr>
<tr><td style='padding: 6px 8px; border-bottom: 1px solid #ddd;'>Método de pago</td><td style='padding: 6px 8px; border-bottom: 1px solid #ddd; text-align: right;'>{{metodo_pago}}</td></tr>
<tr><td style='padding: 6px 8px; border-bottom: 1px solid #ddd;'>Banco</td><td style='padding: 6px 8px; border-bottom: 1px solid #ddd; text-align: right;'>{{banco}}</td></tr>
<tr><td style='padding: 6px 8px; border-bottom: 1px solid #ddd;'>N° Transacción</td><td style='padding: 6px 8px; border-bottom: 1px solid #ddd; text-align: right;'>{{numero_transaccion}}</td></tr>
<tr><td style='padding: 6px 8px; border-bottom: 1px solid #ddd;'>Aplicado a cuota</td><td style='padding: 6px 8px; border-bottom: 1px solid #ddd; text-align: right;'>{{cuota_aplicada}}</td></tr>
<tr style='background-color: #e3f2fd;'>
<td style='padding: 8px; font-weight: bold;'>Saldo pendiente del préstamo</td>
<td style='padding: 8px; text-align: right; font-weight: bold;'>{{saldo_pendiente}}</td>
</tr>
</tbody>
</table>

<h3 style='font-size: 12pt; color: #1565c0; margin: 0 0 8px;'>Distribución del pago</h3>
{{tabla_distribucion}}

{{notas}}

<p style='text-align: justify; margin-top: 25px; color: #555; font-size: 9.5pt;'>
Recibimos del cliente la cantidad arriba indicada como abono al préstamo descrito, quedando
constancia del pago efectuado. Este recibo no constituye constancia de saldo total liquidado.
</p>

<table style='width: 100%; margin-top: 45px;'>
<tr>
<td style='width: 50%; text-align: center; border-top: 1px solid #333; padding-top: 10px;'>
<strong>Firma y Sello</strong>
</td>
<td style='width: 50%; text-align: center; border-top: 1px solid #333; padding-top: 10px;'>
<strong>Recibí conforme</strong>
</td>
</tr>
<tr>
<td style='text-align: center; padding-top: 5px; color: #666; font-size: 10pt;'>{{usuario_registra}}</td>
<td style='text-align: center; padding-top: 5px; color: #666; font-size: 10pt;'>{{cliente_nombre}}</td>
</tr>
</table>

</div>
""";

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
