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

            var cuotaDelDia = cuotasPendientes.FirstOrDefault()?.MontoCuota;
            var montoAtrasado = cuotasVencidas.Sum(c => c.SaldoRestante > 0 ? c.SaldoRestante : c.MontoCuota);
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
                TotalAPagar = cuotaDelDia.HasValue ? cuotaDelDia.Value + montoAtrasado : null,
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