using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Application.Helpers
{
    public static class AmortizacionHelper
    {
        public static List<PlanPago> CalcularAmortizacion(
            Guid prestamoId,
            decimal monto,
            decimal tasaInteresAnual,
            int plazo,
            string tipoCuotaNombre,
            DateTime fechaDesembolso,
            Guid estadoPendienteId)
        {
            var (periodosPorAnio, diasPorPeriodo) = ObtenerPeriodo(tipoCuotaNombre);
            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;
            var n = plazo;

            var cuotas = new List<PlanPago>();
            var saldo = monto;

            var factor = (decimal)Math.Pow((double)(1 + tasaPeriodica), n);
            var cuotaFija = factor == 1
                ? monto / n
                : monto * tasaPeriodica * factor / (factor - 1);

            for (int i = 1; i <= n; i++)
            {
                var interes = saldo * tasaPeriodica;
                var capital = cuotaFija - interes;
                saldo -= capital;

                cuotas.Add(new PlanPago
                {
                    PrestamoId = prestamoId,
                    NumeroCuota = i,
                    FechaVencimiento = CalcularFecha(fechaDesembolso, i, diasPorPeriodo),
                    MontoCuota = Math.Round(cuotaFija, 2),
                    Capital = Math.Round(capital, 2),
                    Interes = Math.Round(interes, 2),
                    SaldoRestante = Math.Round(saldo < 0 ? 0 : saldo, 2),
                    EstadoCuotaId = estadoPendienteId,
                });
            }

            return cuotas;
        }

        private static (int periodosPorAnio, int diasPorPeriodo) ObtenerPeriodo(string tipoCuotaNombre)
        {
            return tipoCuotaNombre.ToLowerInvariant() switch
            {
                "diario" => (365, 1),
                "semanal" => (52, 7),
                "quincenal" => (26, 15),
                "mensual" => (12, 30),
                _ => (12, 30),
            };
        }

        private static DateTime CalcularFecha(DateTime fechaInicio, int numeroCuota, int diasPorPeriodo)
        {
            return diasPorPeriodo switch
            {
                1 => fechaInicio.AddDays(numeroCuota),
                7 => fechaInicio.AddDays(numeroCuota * 7),
                15 => fechaInicio.AddDays(numeroCuota * 15),
                30 => fechaInicio.AddMonths(numeroCuota),
                _ => fechaInicio.AddMonths(numeroCuota),
            };
        }
    }
}
