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
            int? tipoTasa = null,
            List<int>? diasExcluidos = null,
            List<int>? diasEspecificos = null)
        {
            if (plazo <= 0 || monto <= 0)
                return [];

            var fechas = CalcularFechas(fechaDesembolso, plazo, diasPorPeriodo, diasExcluidos, diasEspecificos);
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
                        FechaVencimiento = i - 1 < fechas.Count ? fechas[i - 1] : fechaDesembolso,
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
                2 => CalcularAleman(tenantId, prestamoId, monto, tasaPeriodica, plazo, fechas, estadoPendienteId),
                3 or 5 => CalcularAmericano(tenantId, prestamoId, monto, tasaPeriodica, plazo, fechas, estadoPendienteId),
                _ => CalcularFrances(tenantId, prestamoId, monto, tasaPeriodica, plazo, fechas, estadoPendienteId),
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
            int plazo, IReadOnlyList<DateTime> fechas, Guid estadoPendienteId)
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
                    FechaVencimiento = i - 1 < fechas.Count ? fechas[i - 1] : fechas.LastOrDefault(),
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
            int plazo, IReadOnlyList<DateTime> fechas, Guid estadoPendienteId)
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
                    FechaVencimiento = i - 1 < fechas.Count ? fechas[i - 1] : fechas.LastOrDefault(),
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
            int plazo, IReadOnlyList<DateTime> fechas, Guid estadoPendienteId)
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
                    FechaVencimiento = i - 1 < fechas.Count ? fechas[i - 1] : fechas.LastOrDefault(),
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

        /// <summary>
        /// Lee los días que no se cobra tolerando formatos: JSON de números o de textos
        /// ([0,6], ["6","0"]) y lista separada por comas ("6,0"). Normaliza 7 a 0
        /// (convención ISO donde 7 = domingo) e ignora valores fuera de 0..6.
        /// Nunca devuelve null: una lista vacía significa "no excluye ningún día".
        /// </summary>
        public static List<int> LeerDiasNoCobro(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return [];

            var resultado = new List<int>();
            var limpio = valor.Trim().TrimStart('[').TrimEnd(']').Replace("\"", string.Empty);

            foreach (var parte in limpio.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!int.TryParse(parte, out var dia))
                    continue;

                if (dia == 7)
                    dia = 0;

                if (dia < 0 || dia > 6)
                    continue;

                if (!resultado.Contains(dia))
                    resultado.Add(dia);
            }

            return resultado;
        }

        private static List<DateTime> CalcularFechas(
            DateTime inicio,
            int cantidad,
            int diasPorPeriodo,
            List<int>? diasExcluidos,
            List<int>? diasEspecificos)
        {
            var fechas = new List<DateTime>();
            var fechaActual = inicio;
            var maxIteraciones = cantidad * 10;
            var iteraciones = 0;

            while (fechas.Count < cantidad && iteraciones < maxIteraciones)
            {
                iteraciones++;

                fechaActual = diasEspecificos is { Count: > 0 }
                    ? SiguienteDiaEspecifico(fechaActual, diasEspecificos)
                    : diasPorPeriodo switch
                    {
                        1 => fechaActual.AddDays(1),
                        7 => fechaActual.AddDays(7),
                        15 => fechaActual.AddDays(15),
                        30 => fechaActual.AddMonths(1),
                        _ => fechaActual.AddDays(diasPorPeriodo > 0 ? diasPorPeriodo : 30),
                    };

                if (diasPorPeriodo == 1 && diasExcluidos is { Count: > 0 })
                {
                    while (diasExcluidos.Contains((int)fechaActual.DayOfWeek))
                        fechaActual = fechaActual.AddDays(1);
                }

                fechas.Add(fechaActual);
            }

            return fechas;
        }

        private static DateTime SiguienteDiaEspecifico(DateTime fechaActual, List<int> diasEspecificos)
        {
            var diasOrdenados = diasEspecificos.OrderBy(d => d).ToList();
            var diaActual = fechaActual.Day;

            foreach (var dia in diasOrdenados)
            {
                if (dia > diaActual)
                {
                    var diaDelMes = Math.Min(dia, DateTime.DaysInMonth(fechaActual.Year, fechaActual.Month));
                    var fechaCandidata = new DateTime(fechaActual.Year, fechaActual.Month, diaDelMes, 0, 0, 0, fechaActual.Kind);

                    if (fechaCandidata > fechaActual) return fechaCandidata;
                }
            }

            var siguienteMes = fechaActual.AddMonths(1);
            var primerDia = Math.Min(diasOrdenados.First(), DateTime.DaysInMonth(siguienteMes.Year, siguienteMes.Month));
            return new DateTime(siguienteMes.Year, siguienteMes.Month, primerDia, 0, 0, 0, fechaActual.Kind);
        }

        /// <summary>
        /// Deserializa una lista de días (excluidos o específicos del mes) guardada como JSON.
        /// Devuelve null si no hay datos o el JSON no es válido.
        /// </summary>
        public static List<int>? DeserializarDias(string? json)
        {            if (string.IsNullOrWhiteSpace(json)) return null;

            try
            {
                var lista = System.Text.Json.JsonSerializer.Deserialize<List<int>>(json);
                return lista is { Count: > 0 } ? lista : null;
            }
            catch
            {
                return null;
            }
        }
    }
}