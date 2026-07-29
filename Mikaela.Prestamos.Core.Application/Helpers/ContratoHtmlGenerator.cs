using System.Globalization;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Helpers
{
    public static class ContratoHtmlGenerator
    {
        public static readonly string DefaultTemplateHtml = Domain.Entities.DefaultContractTemplate.Html;

        public static string Generar(ContratoModeloDto modelo) =>
            RenderizarPlantilla(DefaultTemplateHtml, modelo);

        public static string RenderizarPlantilla(string plantilla, ContratoModeloDto modelo)
        {
            var placeholders = BuildPlaceholderDictionary(modelo);
            var result = plantilla;

            result = result.Replace("{{tabla_bienes}}", GenerarTablaBienesHtml(modelo.Garantia));

            foreach (var kvp in placeholders)
                result = result.Replace($"{{{{{kvp.Key}}}}}", kvp.Value);

            result = result.Replace("{{tabla_bienes}}", GenerarTablaBienesHtml(modelo.Garantia));

            return result;
        }

        private static Dictionary<string, string> BuildPlaceholderDictionary(ContratoModeloDto modelo)
        {
            var cultura = new CultureInfo("es-NI");
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["nombre_empresa"] = modelo.EmpresaNombre,
                ["slogan_empresa"] = modelo.EmpresaSlogan,
                ["renovacion_nota"] = modelo.EsRenovacion
                    ? $"<p style='text-align: center; font-weight: bold; color: #1565c0;'>RENOVACIÓN - Sustituye al contrato {modelo.ContratoAnteriorNumero} por saldo refinanciado de C$ {modelo.SaldoAnterior:N2}</p>"
                    : "",
                ["acreedor_nombre"] = modelo.Acreedor.Representante,
                ["acreedor_cedula"] = modelo.Acreedor.Cedula,
                ["acreedor_domicilio"] = modelo.Acreedor.Domicilio,
                ["deudor_nombre"] = modelo.Cliente.NombreCompleto,
                ["deudor_estado_civil"] = modelo.Cliente.EstadoCivil,
                ["deudor_profesion"] = modelo.Cliente.ProfesionOficio,
                ["deudor_domicilio"] = modelo.Cliente.Direccion,
                ["deudor_cedula"] = modelo.Cliente.NumeroDocumento,
                ["monto_numero"] = $"C$ {modelo.Credito.MontoCordobas:N2}",
                ["monto_letras"] = NumeroALetras(modelo.Credito.MontoCordobas),
                ["interes_corriente"] = modelo.Credito.TasaInteresMensual.ToString("N2"),
                ["interes_moratorio"] = modelo.Credito.TasaMoratoria.ToString("N2"),
                ["cuota_numero"] = $"C$ {modelo.Credito.MontoCuota:N2}",
                ["cuota_letras"] = NumeroALetras(modelo.Credito.MontoCuota),
                ["tipo_cuota"] = modelo.Credito.TipoCuota,
                ["periodos"] = modelo.Credito.PlazoDiasOSemanas.ToString(),
                ["plazo"] = $"{modelo.Credito.PlazoDiasOSemanas} {modelo.Credito.TipoCuota.ToLower()}",
                ["fecha_inicio"] = modelo.Credito.FechaInicio.ToString("dd/MM/yyyy"),
                ["fecha_fin"] = modelo.Credito.FechaFinalizacion.ToString("dd/MM/yyyy"),
                ["ubicacion_casa"] = modelo.Garantia.EsCasaHabitacion ? "☑" : "☐",
                ["ubicacion_negocio"] = modelo.Garantia.EsNegocioLocal ? "☑" : "☐",
                ["suma_total"] = $"C$ {modelo.Garantia.SumaTotalEstimada:N2}",
                ["ciudad"] = modelo.Cierre.Ciudad,
                ["dia"] = modelo.Cierre.FechaContrato.Day.ToString(),
                ["mes"] = cultura.DateTimeFormat.GetMonthName(modelo.Cierre.FechaContrato.Month),
                ["anio"] = modelo.Cierre.FechaContrato.Year.ToString(),
            };
        }

        public static string GenerarTablaBienesHtml(GarantiaContratoDto garantia)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("<table style='width: 100%; border-collapse: collapse; margin-top: 10px;' border='1' cellpadding='5'>");
            sb.AppendLine("<thead style='background-color: #f0f0f0;'><tr><th>Item</th><th>Descripción</th><th>Marca/Modelo</th><th>Valor Estimado</th><th>Nuevo</th><th>Usado</th></tr></thead>");
            sb.AppendLine("<tbody>");

            var items = garantia.Items?.ToList() ?? [];
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                sb.AppendLine("<tr>");
                sb.AppendLine($"<td>{i + 1}</td>");
                sb.AppendLine($"<td>{item.Descripcion}</td>");
                sb.AppendLine($"<td>{item.MarcaModelo}</td>");
                sb.AppendLine($"<td style='text-align: right;'>C$ {item.ValorEstimado:N2}</td>");
                sb.AppendLine($"<td style='text-align: center;'>{Checkbox(item.EsNuevo)}</td>");
                sb.AppendLine($"<td style='text-align: center;'>{Checkbox(item.EsUsado)}</td>");
                sb.AppendLine("</tr>");
            }

            if (items.Count == 0)
            {
                for (int i = 1; i <= 3; i++)
                {
                    sb.AppendLine("<tr>");
                    sb.AppendLine($"<td>{i}</td>");
                    sb.AppendLine("<td>&nbsp;</td>");
                    sb.AppendLine("<td>&nbsp;</td>");
                    sb.AppendLine("<td style='text-align: right;'>&nbsp;</td>");
                    sb.AppendLine("<td style='text-align: center;'>☐</td>");
                    sb.AppendLine("<td style='text-align: center;'>☐</td>");
                    sb.AppendLine("</tr>");
                }
            }

            sb.AppendLine($"<tr style='font-weight: bold;'><td colspan='3'>SUMA TOTAL ESTIMADA</td><td style='text-align: right;'>C$ {garantia.SumaTotalEstimada:N2}</td><td colspan='2'></td></tr>");
            sb.AppendLine("</tbody>");
            sb.AppendLine("</table>");
            return sb.ToString();
        }

        private static string Checkbox(bool value) => value ? "☑" : "☐";

        private static string NumeroALetras(decimal numero) => $"{numero:N2}";
    }
}