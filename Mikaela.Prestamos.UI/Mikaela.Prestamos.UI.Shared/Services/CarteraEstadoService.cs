using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Calcula el estado de cobranza de un cliente a partir del plan de pagos del préstamo.
    /// Usado en web y en MAUI (online y offline) para el filtro de estados, la tarjeta
    /// compacta del gestor y el modal de detalle.
    /// </summary>
    public static class CarteraEstadoService
    {
        /// <summary>Días de gracia por defecto antes de considerar una cuota como vencida.</summary>
        public const int DiasGraciaPorDefecto = 3;

        private static readonly string[] EstadosTerminales =
            { "Pagado", "Cancelado", "Castigado", "Refinanciado" };

        public static CarteraEstadoDto Calcular(PrestamoDetalleDto? prestamo, DateOnly? hoy = null, int diasGracia = DiasGraciaPorDefecto)
        {
            var ret = new CarteraEstadoDto();
            if (prestamo is null)
            {
                ret.Estado = CarteraEstadoCliente.SinInformacion;
                ret.EstadoNombre = "Sin información";
                return ret;
            }

            var fechaHoy = hoy ?? DateOnly.FromDateTime(DateTime.Today);

            if (EstadosTerminales.Contains(prestamo.EstadoNombre, StringComparer.OrdinalIgnoreCase))
            {
                ret.Estado = CarteraEstadoCliente.Saldado;
                ret.EstadoNombre = "Saldado";
                ret.CuotasPendientes = 0;
                return ret;
            }

            var plan = prestamo.PlanPagos
                .OrderBy(c => c.NumeroCuota)
                .ToList();

            ret.CuotasPendientes = plan.Count(c => c.EstadoCuotaNombre != "Pagada");

            // Primera cuota impaga (la más antigua sin estar Pagada).
            var cuotaImpaga = plan.FirstOrDefault(c => c.EstadoCuotaNombre != "Pagada");

            // Cuotas en mora: Vencida explícita, o pendiente/parcial cuya fecha + gracia ya pasó.
            var cuotasEnMora = plan.Where(c => c.EstadoCuotaNombre != "Pagada")
                .Where(c => EsCuotaVencida(c, fechaHoy, diasGracia))
                .ToList();

            ret.CuotasEnMora = cuotasEnMora.Count;
            ret.MontoEnMora = cuotasEnMora.Sum(c => c.EstadoCuotaNombre == "Parcial" ? c.SaldoRestante : c.MontoCuota);

            if (cuotaImpaga is null || ret.CuotasEnMora == 0)
            {
                ret.Estado = CarteraEstadoCliente.AlDia;
                ret.EstadoNombre = "Al Día";
                ret.DiasVencido = 0;
                return ret;
            }

            ret.CuotaImpaga = cuotaImpaga;
            ret.DiasVencido = Math.Max(0, fechaHoy.DayNumber - DateOnly.FromDateTime(cuotaImpaga.FechaVencimiento.Date).DayNumber);

            if (EsCuotaVencida(cuotaImpaga, fechaHoy, diasGracia) || prestamo.EstadoNombre == "Mora")
            {
                ret.Estado = CarteraEstadoCliente.Vencido;
                ret.EstadoNombre = "Vencido";
            }
            else
            {
                ret.Estado = CarteraEstadoCliente.MoraCorriente;
                ret.EstadoNombre = "Mora Corriente";
            }

            return ret;
        }

        public static bool EsCuotaVencida(PlanPagoDto cuota, DateOnly hoy, int diasGracia = DiasGraciaPorDefecto)
        {
            if (cuota.EstadoCuotaNombre == "Vencida") return true;
            if (cuota.EstadoCuotaNombre == "Pagada") return false;

            var vencimiento = DateOnly.FromDateTime(cuota.FechaVencimiento.Date);
            return hoy.DayNumber > vencimiento.DayNumber + diasGracia;
        }
    }
}