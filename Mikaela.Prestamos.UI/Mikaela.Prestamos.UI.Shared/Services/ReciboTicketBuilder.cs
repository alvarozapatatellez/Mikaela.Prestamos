using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Arma los datos estructurados del ticket de recibo de pago (ESC/POS, PNG, PDF y texto)
    /// a partir del préstamo en resumen de la visita, el pago registrado y la configuración
    /// del ticket (empresa, concepto) tomada de ParametroGeneral. Nada queda quemado en código.
    /// </summary>
    public static class ReciboTicketBuilder
    {
        public static ReciboImpresionDto Construir(
            string empresaNombre,
            string empresaTelefono,
            string conceptoAbono,
            string conceptoCancelacion,
            PrestamoDetalleDto? prestamo,
            PagoDto? pago,
            decimal? nuevoSaldoPendiente,
            string gestorNombre)
        {
            var planPagos = prestamo?.PlanPagos ?? new List<PlanPagoDto>();

            var cuotasPendientes = planPagos
                .Where(c => !EsPagada(c))
                .OrderBy(c => c.NumeroCuota)
                .ToList();

            var hoy = pago?.FechaPago.Date ?? DateTime.Now.Date;

            var cuotasVencidas = cuotasPendientes
                .Where(c => c.FechaVencimiento.Date < hoy)
                .ToList();

            // La cuota del día es la primera pendiente que aún no está vencida. Si se
            // tomara la primera pendiente a secas, en mora sería una vencida y se
            // contaría dos veces: una en el atrasado y otra en el total a pagar.
            var cuotaDelDia = cuotasPendientes
                .FirstOrDefault(c => c.FechaVencimiento.Date >= hoy)?
                .MontoCuota;

            // Lo que se debe de las cuotas vencidas: la cuota completa si no recibió
            // abono, o lo que falta si quedó parcial. En el plan generado SaldoRestante
            // es el saldo del préstamo después de pagar la cuota, no lo que falta de
            // ella; solo en las parciales PagoService lo reescribe como pendiente de
            // la cuota. Sumar SaldoRestante a secas mezclaba ambos significados y
            // disparaba el monto atrasado del recibo.
            var montoAtrasado = cuotasVencidas.Sum(c =>
                string.Equals(c.EstadoCuotaNombre, "Parcial", StringComparison.OrdinalIgnoreCase)
                    ? (c.SaldoRestante > 0 ? c.SaldoRestante : c.MontoCuota)
                    : c.MontoCuota);

            // El total a pagar es lo que se cobra hoy: la cuota del día (si la hay, es la
            // primera pendiente aún no vencida) más lo atrasado. Cuando todas las cuotas
            // pendientes ya están vencidas no hay cuota del día y el total es el atrasado.
            // Solo si no queda nada pendiente no se imprime la línea.
            var totalAPagar = cuotasPendientes.Count > 0
                ? (cuotaDelDia ?? 0m) + montoAtrasado
                : (decimal?)null;
            var diasMora = cuotasVencidas.Count != 0
                ? Math.Max(0, (hoy - cuotasVencidas.Min(c => c.FechaVencimiento.Date)).Days)
                : 0;

            var saldoAnterior = pago is not null
                ? (nuevoSaldoPendiente ?? 0) + pago.MontoPagado
                : prestamo?.SaldoPendiente ?? 0;

            string concepto = conceptoAbono;
            if (pago is not null && saldoAnterior > 0 && pago.MontoPagado >= saldoAnterior)
                concepto = conceptoCancelacion;

            return new ReciboImpresionDto
            {
                Empresa = empresaNombre,
                TelefonoEmpresa = empresaTelefono,
                NumeroRecibo = pago?.NumeroRecibo ?? string.Empty,
                NumeroPrestamo = prestamo?.Codigo,
                FechaDesembolsoPrestamo = prestamo?.FechaDesembolso,
                FechaVencimientoPrestamo = prestamo?.FechaVencimiento,
                Fecha = pago?.FechaPago ?? DateTime.Now,
                ClienteNombre = prestamo?.ClienteNombre ?? string.Empty,
                DocumentoCliente = prestamo?.ClienteDocumento,
                MontoPagado = pago?.MontoPagado ?? 0m,
                MonedaSimbolo = prestamo?.MonedaSimbolo ?? "C$",
                MetodoPago = pago?.MetodoPagoNombre,
                NumeroTransaccion = pago?.NumeroTransaccion,
                Banco = pago?.Banco,
                SaldoPendiente = nuevoSaldoPendiente,
                GestorNombre = gestorNombre,
                NumeroCuota = pago?.NumeroCuota?.ToString(),
                CuotaDelDia = cuotaDelDia,
                MontoAtrasado = montoAtrasado != 0 ? montoAtrasado : null,
                DiasMora = diasMora != 0 ? diasMora : null,
                TotalAPagar = totalAPagar,
                MontoCancelacion = saldoAnterior,
                Concepto = string.IsNullOrWhiteSpace(concepto) ? "Abono de crédito" : concepto,
                SaldoAnterior = saldoAnterior,
                NuevoSaldo = nuevoSaldoPendiente,
                FechaProximaCuota = cuotasPendientes.FirstOrDefault()?.FechaVencimiento,
                Anulado = pago?.Anulado ?? false,
                FechaAnulacion = pago?.FechaAnulacion,
                UsuarioAnula = pago?.UsuarioAnula,
                MotivoAnulacion = pago?.MotivoAnulacion,
            };
        }

        private static bool EsPagada(PlanPagoDto cuota) =>
            string.Equals(cuota.EstadoCuotaNombre, "Pagada", StringComparison.OrdinalIgnoreCase);
    }
}