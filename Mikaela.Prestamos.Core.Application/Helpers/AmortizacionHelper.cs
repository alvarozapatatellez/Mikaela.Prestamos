using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Application.Helpers
{
    public static class AmortizacionHelper
    {
        public static List<PlanPago> CalcularAmortizacion(
            Guid tenantId,
            Guid prestamoId,
            decimal monto,
            decimal tasaInteres,
            int plazo,
            int diasPorPeriodo,
            int periodosPorAnio,
            DateTime fechaDesembolso,
            Guid estadoPendienteId,
            int? metodoInteres = null,
            int? tipoTasa = null)
        {
            if (plazo <= 0 || monto <= 0)
                return [];

            var cuotas = new List<PlanPago>();
            var saldo = monto;
            var esFlat = metodoInteres == 4;

            if (esFlat)
            {
                var totalInteres = monto * tasaInteres / 100m;
                var capitalPorCuota = monto / plazo;
                var interesPorCuota = totalInteres / plazo;
                var cuotaFija = capitalPorCuota + interesPorCuota;

                for (int i = 1; i <= plazo; i++)
                {
                    var capital = i == plazo ? saldo : capitalPorCuota;
                    var interes = i == plazo ? totalInteres - (interesPorCuota * (plazo - 1)) : interesPorCuota;
                    var cuota = capital + interes;
                    saldo -= capital;
                    if (saldo < 0) saldo = 0;

                    cuotas.Add(new PlanPago
                    {
                        TenantId = tenantId,
                        PrestamoId = prestamoId,
                        NumeroCuota = i,
                        FechaVencimiento = CalcularFecha(fechaDesembolso, i, diasPorPeriodo),
                        MontoCuota = Math.Round(cuota, 2),
                        Capital = Math.Round(capital, 2),
                        Interes = Math.Round(interes, 2),
                        SaldoRestante = Math.Round(saldo, 2),
                        EstadoCuotaId = estadoPendienteId,
                    });
                }

                AjustarUltimaCuota(cuotas, monto);
                return cuotas;
            }

            var tasaPeriodica = tipoTasa switch
            {
                2 => tasaInteres / 100m,
                3 => tasaInteres / 100m,
                _ => tasaInteres / 100m / periodosPorAnio,
            };

            cuotas = metodoInteres switch
            {
                2 => CalcularAleman(tenantId, prestamoId, monto, tasaPeriodica, plazo, diasPorPeriodo, fechaDesembolso, estadoPendienteId),
                3 or 5 => CalcularAmericano(tenantId, prestamoId, monto, tasaPeriodica, plazo, diasPorPeriodo, fechaDesembolso, estadoPendienteId),
                _ => CalcularFrances(tenantId, prestamoId, monto, tasaPeriodica, plazo, diasPorPeriodo, fechaDesembolso, estadoPendienteId),
            };

            AjustarUltimaCuota(cuotas, monto);
            return cuotas;
        }

        /// <summary>
        /// Ajusta la última cuota para que la suma de capitales coincida exactamente con el monto,
        /// eliminando la desviación por redondeo de cada cuota (ej: 30 x 233.33 = 6999.90 en vez de 7000.00).
        /// </summary>
        internal static void AjustarUltimaCuota(List<PlanPago> cuotas, decimal monto)
        {
            if (cuotas.Count == 0) return;

            var diferencia = monto - cuotas.Sum(c => c.Capital);
            if (diferencia == 0) return;

            var ultima = cuotas[^1];
            ultima.Capital = Math.Round(ultima.Capital + diferencia, 2);
            ultima.MontoCuota = Math.Round(ultima.Capital + ultima.Interes, 2);

            var saldo = monto;
            foreach (var cuota in cuotas)
            {
                saldo -= cuota.Capital;
                cuota.SaldoRestante = Math.Round(saldo < 0 ? 0 : saldo, 2);
            }
        }

        private static List<PlanPago> CalcularFrances(
            Guid tenantId, Guid prestamoId, decimal monto, decimal tasaPeriodica,
            int plazo, int diasPorPeriodo, DateTime fechaDesembolso, Guid estadoPendienteId)
        {
            var cuotas = new List<PlanPago>();
            var saldo = monto;
            var cuotaFija = CalcularCuotaFija(monto, tasaPeriodica, plazo);

            for (int i = 1; i <= plazo; i++)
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

        private static List<PlanPago> CalcularAleman(
            Guid tenantId, Guid prestamoId, decimal monto, decimal tasaPeriodica,
            int plazo, int diasPorPeriodo, DateTime fechaDesembolso, Guid estadoPendienteId)
        {
            var cuotas = new List<PlanPago>();
            var saldo = monto;
            var capitalFijo = monto / plazo;

            for (int i = 1; i <= plazo; i++)
            {
                var interes = saldo * tasaPeriodica;
                var capital = i == plazo ? saldo : capitalFijo;
                var cuota = capital + interes;
                saldo -= capital;
                if (saldo < 0) saldo = 0;

                cuotas.Add(new PlanPago
                {
                    TenantId = tenantId,
                    PrestamoId = prestamoId,
                    NumeroCuota = i,
                    FechaVencimiento = CalcularFecha(fechaDesembolso, i, diasPorPeriodo),
                    MontoCuota = Math.Round(cuota, 2),
                    Capital = Math.Round(capital, 2),
                    Interes = Math.Round(interes, 2),
                    SaldoRestante = Math.Round(saldo, 2),
                    EstadoCuotaId = estadoPendienteId,
                });
            }

            return cuotas;
        }

        private static List<PlanPago> CalcularAmericano(
            Guid tenantId, Guid prestamoId, decimal monto, decimal tasaPeriodica,
            int plazo, int diasPorPeriodo, DateTime fechaDesembolso, Guid estadoPendienteId)
        {
            var cuotas = new List<PlanPago>();
            var saldo = monto;

            for (int i = 1; i <= plazo; i++)
            {
                var interes = saldo * tasaPeriodica;
                var capital = i == plazo ? saldo : 0;
                var cuota = capital + interes;
                saldo -= capital;
                if (saldo < 0) saldo = 0;

                cuotas.Add(new PlanPago
                {
                    TenantId = tenantId,
                    PrestamoId = prestamoId,
                    NumeroCuota = i,
                    FechaVencimiento = CalcularFecha(fechaDesembolso, i, diasPorPeriodo),
                    MontoCuota = Math.Round(cuota, 2),
                    Capital = Math.Round(capital, 2),
                    Interes = Math.Round(interes, 2),
                    SaldoRestante = Math.Round(saldo, 2),
                    EstadoCuotaId = estadoPendienteId,
                });
            }

            return cuotas;
        }

        public static decimal CalcularCuotaFija(decimal monto, decimal tasaInteresAnual, int plazo, int periodosPorAnio)
        {
            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;
            return CalcularCuotaFija(monto, tasaPeriodica, plazo);
        }

        public static int CalcularPlazoPorCuotaFija(decimal monto, decimal tasaInteresAnual, int periodosPorAnio, decimal cuotaDeseada)
        {
            if (cuotaDeseada <= 0) return 0;
            if (monto <= 0) return 0;

            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;
            if (tasaPeriodica <= 0)
            {
                var plazoSinInteres = (int)Math.Ceiling(monto / cuotaDeseada);
                return plazoSinInteres <= 0 ? 1 : plazoSinInteres;
            }

            var factor = cuotaDeseada / (cuotaDeseada - monto * tasaPeriodica);

            if (factor <= 1) return 0;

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