namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public static class DefaultReciboTemplate
    {
        public static readonly string Html =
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
    }
}
