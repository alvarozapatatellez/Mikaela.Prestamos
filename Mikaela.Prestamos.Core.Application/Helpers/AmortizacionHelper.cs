using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Application.Helpers
{
    public static class AmortizacionHelper
    {
        /// <summary>
        /// Calcula el plan completo de pagos usando los datos configurables del tipo de cuota.
        /// </summary>
        public static List<PlanPago> CalcularAmortizacion(
            Guid tenantId,
            Guid prestamoId,
            decimal monto,
            decimal tasaInteresAnual,
            int plazo,
            int diasPorPeriodo,
            int periodosPorAnio,
            DateTime fechaDesembolso,
            Guid estadoPendienteId)
        {
            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;
            var n = plazo;
            var cuotaFija = CalcularCuotaFija(monto, tasaPeriodica, n);

            var cuotas = new List<PlanPago>();
            var saldo = monto;

            for (int i = 1; i <= n; i++)
            {
                var interes = saldo * tasaPeriodica;
                var capital = cuotaFija - interes;
                saldo -= capital;

                cuotas.Add(new PlanPago
                {
                    TenantId = tenantId,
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

        /// <summary>
        /// Calcula únicamente el monto de la cuota fija (sin generar el plan).
        /// </summary>
        public static decimal CalcularCuotaFija(decimal monto, decimal tasaInteresAnual, int plazo, int periodosPorAnio)
        {
            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;
            return CalcularCuotaFija(monto, tasaPeriodica, plazo);
        }

        /// <summary>
        /// Calcula el plazo necesario para pagar un monto con una cuota fija deseada.
        /// </summary>
        public static int CalcularPlazoPorCuotaFija(decimal monto, decimal tasaInteresAnual, int periodosPorAnio, decimal cuotaDeseada)
        {
            if (cuotaDeseada <= 0) return 0;
            if (monto <= 0) return 0;

            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;
            if (tasaPeriodica <= 0)
            {
                // Sin interés: capital dividido por cuota.
                var plazoSinInteres = (int)Math.Ceiling(monto / cuotaDeseada);
                return plazoSinInteres <= 0 ? 1 : plazoSinInteres;
            }

            // Cuota = monto * r * (1+r)^n / ((1+r)^n - 1)
            // Despejando n: n = ln( cuota / (cuota - monto*r) ) / ln(1+r)
            var factor = cuotaDeseada / (cuotaDeseada - monto * tasaPeriodica);

            if (factor <= 1) return 0; // la cuota deseada no cubre ni los intereses

            var n = Math.Log((double)factor) / Math.Log((double)(1 + tasaPeriodica));
            var plazoCalculado = (int)Math.Ceiling(n);
            return plazoCalculado <= 0 ? 1 : plazoCalculado;
        }

        private static decimal CalcularCuotaFija(decimal monto, decimal tasaPeriodica, int n)
        {
            if (n <= 0) return 0;

            if (tasaPeriodica == 0)
                return monto / n;

            var factor = (decimal)Math.Pow((double)(1 + tasaPeriodica), n);
            return factor == 1
                ? monto / n
                : monto * tasaPeriodica * factor / (factor - 1);
        }

        private static DateTime CalcularFecha(DateTime fechaInicio, int numeroCuota, int diasPorPeriodo)
        {
            return diasPorPeriodo switch
            {
                1 => fechaInicio.AddDays(numeroCuota),
                7 => fechaInicio.AddDays(numeroCuota * 7),
                15 => fechaInicio.AddDays(numeroCuota * 15),
                30 => fechaInicio.AddMonths(numeroCuota),
                _ => fechaInicio.AddDays(numeroCuota * diasPorPeriodo),
            };
        }
    }
}
