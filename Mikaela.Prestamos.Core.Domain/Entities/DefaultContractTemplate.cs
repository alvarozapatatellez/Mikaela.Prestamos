namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public static class DefaultContractTemplate
    {
        public static readonly string Html =
"""
<div style='font-family: Arial, sans-serif; font-size: 11pt; line-height: 1.6; max-width: 800px; margin: 0 auto;'>

<!-- ==================== PÁGINA 1: CONTRATO ==================== -->
<div style='page-break-after: always; padding: 20px;'>

<div style='text-align: center; margin-bottom: 30px; border-bottom: 2px solid #1565c0; padding-bottom: 15px;'>
<h1 style='margin: 0; font-size: 18pt; color: #1565c0;'>{{nombre_empresa}}</h1>
<p style='margin: 5px 0 0; font-size: 10pt; color: #666; font-style: italic;'>{{slogan_empresa}}</p>
</div>

<h2 style='text-align: center; font-size: 14pt; margin-bottom: 25px; text-transform: uppercase; color: #333;'>
CONTRATO DE PRÉSTAMO CON GARANTÍA MOBILIARIA
</h2>

{{renovacion_nota}}

<p style='text-align: justify; margin-bottom: 15px;'>
Comparecen a la celebración del presente contrato, por una parte,
<strong>{{acreedor_nombre}}</strong>, mayor de edad, con número de cédula <strong>{{acreedor_cedula}}</strong>,
con domicilio en <strong>{{acreedor_domicilio}}</strong>, a quien en adelante se le denominará
<strong>EL ACREEDOR</strong>; y por la otra parte,
<strong>{{deudor_nombre}}</strong>, mayor de edad, estado civil <strong>{{deudor_estado_civil}}</strong>,
de oficio <strong>{{deudor_profesion}}</strong>, con domicilio en <strong>{{deudor_domicilio}}</strong>,
con número de cédula <strong>{{deudor_cedula}}</strong>, a quien en adelante se le denominará
<strong>EL DEUDOR</strong>. En la ciudad de <strong>{{ciudad}}</strong>.
</p>

<h3 style='font-size: 12pt; color: #1565c0; margin-top: 20px;'>PRIMERA — OTORGAMIENTO DEL CRÉDITO Y DESTINO</h3>
<p style='text-align: justify; margin-bottom: 12px;'>
EL ACREEDOR otorga a EL DEUDOR un préstamo por la suma de <strong>{{monto_numero}}</strong>
({{monto_letras}} Córdobas), el cual será destinado a fines lícitos de su actividad económica.
</p>

<h3 style='font-size: 12pt; color: #1565c0; margin-top: 20px;'>SEGUNDA — TASA DE INTERÉS CORRIENTE Y MORATORIO</h3>
<p style='text-align: justify; margin-bottom: 12px;'>
El préstamo devengará una tasa de interés corriente del <strong>{{interes_corriente}}%</strong>
mensual sobre saldo principal, pagadero en cada cuota. En caso de mora, se aplicará un interés
moratorio del <strong>{{interes_moratorio}}%</strong> calculado sobre el Saldo de Capital Vencido.
</p>

<h3 style='font-size: 12pt; color: #1565c0; margin-top: 20px;'>TERCERA — PLAZO Y MONTO DE LAS CUOTAS</h3>
<p style='text-align: justify; margin-bottom: 12px;'>
EL DEUDOR se obliga a pagar a EL ACREEDOR cuotas de <strong>{{cuota_numero}}</strong>
({{cuota_letras}} Córdobas), con una frecuencia <strong>{{tipo_cuota}}</strong>,
por un plazo total de <strong>{{periodos}}</strong> períodos
(<strong>{{plazo}}</strong>).
La fecha de inicio es <strong>{{fecha_inicio}}</strong> y la fecha de finalización es
<strong>{{fecha_fin}}</strong>.
</p>

<h3 style='font-size: 12pt; color: #1565c0; margin-top: 20px;'>CUARTA — LUGAR, FORMA Y MEDIOS DE PAGO</h3>
<p style='text-align: justify; margin-bottom: 12px;'>
Los pagos se realizarán de forma periódica en efectivo directamente al gestor de cobro autorizado,
en moneda de curso legal, en el lugar que para tal efecto se convenga. El pago anticipado de la
deuda podrá realizarse sin penalidad alguna.
</p>

<h3 style='font-size: 12pt; color: #1565c0; margin-top: 20px;'>QUINTA — GARANTÍA MOBILIARIA</h3>
<p style='text-align: justify; margin-bottom: 12px;'>
EL DEUDOR constituye a favor de EL ACREEDOR una garantía mobiliaria sobre los bienes descritos
en la página 2 de este contrato, como garantía del cumplimiento de todas las obligaciones
derivadas del presente contrato, incluyendo capital, intereses, moras y gastos de recuperación
judicial. EL DEUDOR se obliga a mantener los bienes en buen estado y a informar a EL ACREEDOR
cualquier cambio de ubicación.
</p>

<h3 style='font-size: 12pt; color: #1565c0; margin-top: 20px;'>SEXTA — INCUMPLIMIENTO Y MORA</h3>
<p style='text-align: justify; margin-bottom: 12px;'>
El incumplimiento de cualquiera de las obligaciones pactadas dará derecho a EL ACREEDOR para
exigir el pago anticipado del saldo total adeudado, sin necesidad de interpelación previa,
además de los intereses moratorios establecidos en la cláusula segunda.
</p>

<h3 style='font-size: 12pt; color: #1565c0; margin-top: 20px;'>SÉPTIMA — JURISDICCIÓN Y COMPETENCIA</h3>
<p style='text-align: justify; margin-bottom: 12px;'>
Para la interpretación y cumplimiento del presente contrato, las partes se someten a la
jurisdicción de los tribunales competentes de la ciudad de {{ciudad}}, renunciando a cualquier
otro fuero que pudiera corresponderles.
</p>

<div style='text-align: center; margin-top: 30px;'>
<span style='border: 2px solid #1565c0; border-radius: 50%; padding: 5px 12px; color: #1565c0; font-weight: bold;'>1</span>
</div>
</div>

<!-- ==================== PÁGINA 2: GARANTÍA + FIRMAS ==================== -->
<div style='padding: 20px;'>

<h3 style='font-size: 13pt; color: #1565c0; margin-bottom: 15px; text-align: center;'>
DECLARACIÓN DE DEPÓSITO Y DETALLE DE GARANTÍAS MOBILIARIAS
</h3>

<p style='text-align: justify; margin-bottom: 15px;'>
EL DEUDOR se constituye en depositario de los bienes empeñados, obligándose a conservarlos en
buen estado en la ubicación que se especifica a continuación, hasta la total cancelación de
la deuda. Los bienes no podrán ser removidos, vendidos ni gravados sin autorización escrita
de EL ACREEDOR.
</p>

<p style='margin-bottom: 10px;'><strong>Ubicación de las garantías:</strong></p>
<ul style='margin-bottom: 15px;'>
<li>{{ubicacion_casa}} Casa de Habitación</li>
<li>{{ubicacion_negocio}} Negocio / Local</li>
</ul>

{{tabla_bienes}}

<p style='text-align: right; margin-top: 10px; font-weight: bold;'>
VALOR TOTAL DE LA GARANTÍA: {{suma_total}}
</p>

<h3 style='font-size: 13pt; color: #1565c0; margin-top: 30px; margin-bottom: 15px; text-align: center;'>
ACEPTACIÓN Y FIRMAS
</h3>

<p style='text-align: justify; margin-bottom: 15px;'>
En señal de conformidad y aceptación de todas y cada una de las cláusulas del presente contrato,
las partes firman el presente documento en dos ejemplares del mismo tenor y valor, en la ciudad
de <strong>{{ciudad}}</strong>, a los <strong>{{dia}}</strong> días del mes de
<strong>{{mes}}</strong> del <strong>{{anio}}</strong>.
</p>

<table style='width: 100%; margin-top: 50px;'>
<tr>
<td style='width: 50%; text-align: center; border-top: 1px solid #333; padding-top: 10px;'>
<strong>EL ACREEDOR</strong>
</td>
<td style='width: 50%; text-align: center; border-top: 1px solid #333; padding-top: 10px;'>
<strong>EL DEUDOR</strong>
</td>
</tr>
<tr>
<td style='text-align: center; padding-top: 5px;'>{{acreedor_nombre}}</td>
<td style='text-align: center; padding-top: 5px;'>{{deudor_nombre}}</td>
</tr>
<tr>
<td style='text-align: center; color: #666; font-size: 10pt;'>{{acreedor_cedula}}</td>
<td style='text-align: center; color: #666; font-size: 10pt;'>{{deudor_cedula}}</td>
</tr>
</table>

<div style='text-align: center; margin-top: 30px;'>
<span style='border: 2px solid #1565c0; border-radius: 50%; padding: 5px 12px; color: #1565c0; font-weight: bold;'>2</span>
</div>
</div>
</div>
""";
    }
}
