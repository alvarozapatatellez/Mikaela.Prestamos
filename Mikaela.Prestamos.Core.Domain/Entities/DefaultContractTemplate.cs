namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public static class DefaultContractTemplate
    {
        public static readonly string Html =
"""
<div style='font-family: Arial, sans-serif; font-size: 12pt; line-height: 1.5; max-width: 800px; margin: 0 auto;'>
<div style='page-break-after: always;'>
<div style='text-align: center; margin-bottom: 20px;'>
<h2 style='margin: 0;'>{{nombre_empresa}}</h2>
<p style='margin: 0; font-size: 10pt;'>{{slogan_empresa}}</p>
</div>
<h1 style='text-align: center; font-size: 16pt; margin-bottom: 20px;'>CONTRATO DE PRÉSTAMO CON GARANTÍA MOBILIARIA</h1>
{{renovacion_nota}}
<p style='text-align: justify;'>
En la ciudad de <strong>{{ciudad}}</strong>, comparecen a la celebración del presente contrato, por una parte,
<strong>{{acreedor_nombre}}</strong>, mayor de edad, con número de cédula <strong>{{acreedor_cedula}}</strong>,
con domicilio en <strong>{{acreedor_domicilio}}</strong>, a quien en adelante se le denominará <strong>EL ACREEDOR</strong>;
y por la otra parte,
<strong>{{deudor_nombre}}</strong>, mayor de edad, estado civil <strong>{{deudor_estado_civil}}</strong>,
de oficio <strong>{{deudor_profesion}}</strong>, con domicilio en <strong>{{deudor_domicilio}}</strong>,
con número de cédula <strong>{{deudor_cedula}}</strong>, a quien en adelante se le denominará <strong>EL DEUDOR</strong>.
</p>
<h3>CLÁUSULA PRIMERA (Otorgamiento del Crédito y Destino)</h3>
<p>EL ACREEDOR otorga a EL DEUDOR un préstamo por la suma de <strong>{{monto_numero}}</strong>
({{monto_letras}} Córdobas), el cual será destinado a fines lícitos de su actividad económica.</p>
<h3>CLÁUSULA SEGUNDA (Tasa de Interés Corriente y Moratorio)</h3>
<p>El préstamo devengará una tasa de interés corriente del <strong>{{interes_corriente}}%</strong>
sobre saldo principal, pagadero en cada cuota. En caso de mora, se aplicará un interés moratorio del
<strong>{{interes_moratorio}}%</strong> calculado sobre el Saldo de Capital Vencido.</p>
<h3>CLÁUSULA TERCERA (Plazo y Monto de las Cuotas)</h3>
<p>EL DEUDOR se obliga a pagar a EL ACREEDOR cuotas de <strong>{{cuota_numero}}</strong>
({{cuota_letras}} Córdobas), con una frecuencia <strong>{{tipo_cuota}}</strong>,
por un plazo total de <strong>{{periodos}}</strong> períodos. La fecha de inicio es
<strong>{{fecha_inicio}}</strong> y la fecha de finalización es
<strong>{{fecha_fin}}</strong>.</p>
<h3>CLÁUSULA CUARTA (Lugar, Forma y Medios de Pago)</h3>
<p>Los pagos se realizarán de forma periódica en efectivo directamente al gestor de cobro autorizado,
en moneda de curso legal, en el lugar que para tal efecto se convenga.</p>
<h3>CLÁUSULA QUINTA (Garantía Mobiliaria)</h3>
<p>EL DEUDOR constituye a favor de EL ACREEDOR una garantía mobiliaria sobre los bienes descritos en la página 2
de este contrato, como garantía del cumplimiento de todas las obligaciones derivadas del presente contrato,
incluyendo capital, intereses, moras y gastos de recuperación judicial.</p>
<div style='text-align: center; margin-top: 40px;'><span style='border: 2px solid #1565c0; border-radius: 50%; padding: 5px 12px; color: #1565c0; font-weight: bold;'>1</span></div>
</div>
<div>
<h3>Declaración de Depósito</h3>
<p>EL DEUDOR se constituye en depositario de los bienes empeñados, obligándose a conservarlos en buen estado
en la ubicación que se especifica a continuación, hasta la total cancelación de la deuda.</p>
<h3>Detalle de Garantías Mobiliarias</h3>
<p>Ubicación de las garantías:</p>
<ul>
<li>{{ubicacion_casa}} Casa de Habitación</li>
<li>{{ubicacion_negocio}} Negocio/Local</li>
</ul>
{{tabla_bienes}}
<h3>CLÁUSULA SEXTA (Aceptación)</h3>
<p>En señal de conformidad y aceptación de todas y cada una de las cláusulas del presente contrato,
las partes firman el presente documento en dos ejemplares del mismo tenor y valor, en la ciudad de
<strong>{{ciudad}}</strong>, a los <strong>{{dia}}</strong> días del mes de
<strong>{{mes}}</strong> del <strong>{{anio}}</strong>.</p>
<table style='width: 100%; margin-top: 60px;'>
<tr>
<td style='width: 50%; text-align: center; border-top: 1px solid #000; padding-top: 10px;'>EL ACREEDOR</td>
<td style='width: 50%; text-align: center; border-top: 1px solid #000; padding-top: 10px;'>EL DEUDOR</td>
</tr>
<tr>
<td style='text-align: center;'>{{acreedor_nombre}}</td>
<td style='text-align: center;'>{{deudor_nombre}}</td>
</tr>
</table>
<div style='text-align: center; margin-top: 40px;'><span style='border: 2px solid #1565c0; border-radius: 50%; padding: 5px 12px; color: #1565c0; font-weight: bold;'>2</span></div>
</div>
</div>
""";
    }
}
