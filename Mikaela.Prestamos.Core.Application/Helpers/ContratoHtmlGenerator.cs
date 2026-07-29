using System.Globalization;
using System.Text;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Helpers
{
    public static class ContratoHtmlGenerator
    {
        public static string Generar(ContratoModeloDto modelo)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<div style='font-family: Arial, sans-serif; font-size: 12pt; line-height: 1.5; max-width: 800px; margin: 0 auto;'>");

            sb.AppendLine("<div style='page-break-after: always;'>");
            sb.AppendLine("<div style='text-align: center; margin-bottom: 20px;'>");
            sb.AppendLine($"<h2 style='margin: 0;'>{modelo.EmpresaNombre}</h2>");
            sb.AppendLine($"<p style='margin: 0; font-size: 10pt;'>{modelo.EmpresaSlogan}</p>");
            sb.AppendLine("</div>");

            sb.AppendLine("<h1 style='text-align: center; font-size: 16pt; margin-bottom: 20px;'>CONTRATO DE PRÉSTAMO CON GARANTÍA MOBILIARIA</h1>");

            if (modelo.EsRenovacion)
            {
                sb.AppendLine($"<p style='text-align: center; font-weight: bold; color: #1565c0;'>RENOVACIÓN - Sustituye al contrato {modelo.ContratoAnteriorNumero} por saldo refinanciado de C$ {modelo.SaldoAnterior:N2}</p>");
            }

            sb.AppendLine("<p style='text-align: justify;'>");
            sb.AppendLine($"En la ciudad de <strong>{modelo.Cierre.Ciudad}</strong>, comparecen a la celebración del presente contrato, por una parte, ");
            sb.AppendLine($"<strong>{modelo.Acreedor.Representante}</strong>, mayor de edad, con número de cédula <strong>{modelo.Acreedor.Cedula}</strong>, ");
            sb.AppendLine($"con domicilio en <strong>{modelo.Acreedor.Domicilio}</strong>, a quien en adelante se le denominará <strong>EL ACREEDOR</strong>; ");
            sb.AppendLine("y por la otra parte, ");
            sb.AppendLine($"<strong>{modelo.Cliente.NombreCompleto}</strong>, mayor de edad, estado civil <strong>{modelo.Cliente.EstadoCivil}</strong>, ");
            sb.AppendLine($"de oficio <strong>{modelo.Cliente.ProfesionOficio}</strong>, con domicilio en <strong>{modelo.Cliente.Direccion}</strong>, ");
            sb.AppendLine($"con número de cédula <strong>{modelo.Cliente.NumeroDocumento}</strong>, a quien en adelante se le denominará <strong>EL DEUDOR</strong>.");
            sb.AppendLine("</p>");

            sb.AppendLine($"<h3>CLÁUSULA PRIMERA (Otorgamiento del Crédito y Destino)</h3>");
            sb.AppendLine($"<p>EL ACREEDOR otorga a EL DEUDOR un préstamo por la suma de <strong>C$ {modelo.Credito.MontoCordobas:N2}</strong> ");
            sb.AppendLine($"({NumeroALetras(modelo.Credito.MontoCordobas)} Córdobas), el cual será destinado a fines lícitos de su actividad económica.</p>");

            sb.AppendLine($"<h3>CLÁUSULA SEGUNDA (Tasa de Interés Corriente y Moratorio)</h3>");
            sb.AppendLine($"<p>El préstamo devengará una tasa de interés corriente del <strong>{modelo.Credito.TasaInteresMensual:N2}%</strong> ");
            sb.AppendLine($"sobre saldo principal, pagadero en cada cuota. En caso de mora, se aplicará un interés moratorio del ");
            sb.AppendLine($"<strong>{modelo.Credito.TasaMoratoria:N2}%</strong> calculado sobre el Saldo de Capital Vencido.</p>");

            sb.AppendLine($"<h3>CLÁUSULA TERCERA (Plazo y Monto de las Cuotas)</h3>");
            sb.AppendLine($"<p>EL DEUDOR se obliga a pagar a EL ACREEDOR cuotas de <strong>C$ {modelo.Credito.MontoCuota:N2}</strong> ");
            sb.AppendLine($"({NumeroALetras(modelo.Credito.MontoCuota)} Córdobas), con una frecuencia <strong>{modelo.Credito.TipoCuota}</strong>, ");
            sb.AppendLine($"por un plazo total de <strong>{modelo.Credito.PlazoDiasOSemanas}</strong> períodos. La fecha de inicio es ");
            sb.AppendLine($"<strong>{modelo.Credito.FechaInicio:dd/MM/yyyy}</strong> y la fecha de finalización es ");
            sb.AppendLine($"<strong>{modelo.Credito.FechaFinalizacion:dd/MM/yyyy}</strong>.</p>");

            sb.AppendLine($"<h3>CLÁUSULA CUARTA (Lugar, Forma y Medios de Pago)</h3>");
            sb.AppendLine("<p>Los pagos se realizarán de forma periódica en efectivo directamente al gestor de cobro autorizado, ");
            sb.AppendLine("en moneda de curso legal, en el lugar que para tal efecto se convenga.</p>");

            sb.AppendLine($"<h3>CLÁUSULA QUINTA (Garantía Mobiliaria)</h3>");
            sb.AppendLine("<p>EL DEUDOR constituye a favor de EL ACREEDOR una garantía mobiliaria sobre los bienes descritos en la página 2 ");
            sb.AppendLine("de este contrato, como garantía del cumplimiento de todas las obligaciones derivadas del presente contrato, ");
            sb.AppendLine("incluyendo capital, intereses, moras y gastos de recuperación judicial.</p>");

            sb.AppendLine("<div style='text-align: center; margin-top: 40px;'><span style='border: 2px solid #1565c0; border-radius: 50%; padding: 5px 12px; color: #1565c0; font-weight: bold;'>1</span></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<div>");
            sb.AppendLine("<h3>Declaración de Depósito</h3>");
            sb.AppendLine("<p>EL DEUDOR se constituye en depositario de los bienes empeñados, obligándose a conservarlos en buen estado ");
            sb.AppendLine("en la ubicación que se especifica a continuación, hasta la total cancelación de la deuda.</p>");

            sb.AppendLine("<h3>Detalle de Garantías Mobiliarias</h3>");
            sb.AppendLine("<p>Ubicación de las garantías:</p>");
            sb.AppendLine("<ul>");
            sb.AppendLine($"<li>{Checkbox(modelo.Garantia.EsCasaHabitacion)} Casa de Habitación</li>");
            sb.AppendLine($"<li>{Checkbox(modelo.Garantia.EsNegocioLocal)} Negocio/Local</li>");
            sb.AppendLine("</ul>");

            sb.Append(GenerarTablaBienesHtml(modelo.Garantia));

            sb.AppendLine($"<h3>CLÁUSULA SEXTA (Aceptación)</h3>");
            sb.AppendLine("<p>En señal de conformidad y aceptación de todas y cada una de las cláusulas del presente contrato, ");
            sb.AppendLine("las partes firman el presente documento en dos ejemplares del mismo tenor y valor, en la ciudad de ");
            var cultura = new CultureInfo("es-NI");
            sb.AppendLine($"<strong>{modelo.Cierre.Ciudad}</strong>, a los <strong>{modelo.Cierre.FechaContrato.Day}</strong> días del mes de ");
            sb.AppendLine($"<strong>{cultura.DateTimeFormat.GetMonthName(modelo.Cierre.FechaContrato.Month)}</strong> del <strong>{modelo.Cierre.FechaContrato.Year}</strong>.</p>");

            sb.AppendLine("<table style='width: 100%; margin-top: 60px;'>");
            sb.AppendLine("<tr>");
            sb.AppendLine("<td style='width: 50%; text-align: center; border-top: 1px solid #000; padding-top: 10px;'>EL ACREEDOR</td>");
            sb.AppendLine("<td style='width: 50%; text-align: center; border-top: 1px solid #000; padding-top: 10px;'>EL DEUDOR</td>");
            sb.AppendLine("</tr>");
            sb.AppendLine("<tr>");
            sb.AppendLine($"<td style='text-align: center;'>{modelo.Acreedor.Representante}</td>");
            sb.AppendLine($"<td style='text-align: center;'>{modelo.Cliente.NombreCompleto}</td>");
            sb.AppendLine("</tr>");
            sb.AppendLine("</table>");

            sb.AppendLine("<div style='text-align: center; margin-top: 40px;'><span style='border: 2px solid #1565c0; border-radius: 50%; padding: 5px 12px; color: #1565c0; font-weight: bold;'>2</span></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("</div>");
            return sb.ToString();
        }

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
                ["plazo"] = $"{modelo.Credito.PlazoDiasOSemanas} {modelo.Credito.TipoCuota.ToLower()}",
                ["cuota_numero"] = $"C$ {modelo.Credito.MontoCuota:N2}",
                ["cuota_letras"] = NumeroALetras(modelo.Credito.MontoCuota),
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
            var sb = new StringBuilder();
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

        private static string NumeroALetras(decimal numero)
        {
            return $"{numero:N2}";
        }
    }
}