namespace Mikaela.Prestamos.UI.Shared.Helpers
{
    public enum TipoTasa
    {
        Anual = 1,
        Flat = 2,
        Periodica = 3
    }

    public enum MetodoInteres
    {
        Frances = 1,
        Aleman = 2,
        Americano = 3,
        FlatFijo = 4,
        SoloInteres = 5
    }

    public enum FrecuenciaPago
    {
        Diario = 1,
        Semanal = 2,
        Quincenal = 3,
        Mensual = 4,
        Manual = 5,
        DiasEspecificos = 6
    }

    public class CuotaTabla
    {
        public int Numero { get; set; }
        public DateTime Fecha { get; set; }
        public decimal Capital { get; set; }
        public decimal Interes { get; set; }
        public decimal TotalCuota { get; set; }
        public decimal SaldoRestante { get; set; }
    }

    public class ResultadoSimulacion
    {
        public decimal MontoPrestamo { get; set; }
        public decimal TasaInteres { get; set; }
        public decimal TasaOriginal { get; set; }
        public decimal TotalIntereses { get; set; }
        public decimal TotalPagar { get; set; }
        public int CantidadCuotas { get; set; }
        public decimal CuotaMensual { get; set; }
        public decimal CuotaMinima { get; set; }
        public decimal CuotaMaxima { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public TipoTasa TipoTasa { get; set; }
        public MetodoInteres Metodo { get; set; }
        public FrecuenciaPago Frecuencia { get; set; }
        public List<DayOfWeek>? DiasExcluidos { get; set; }
        public List<int>? DiasEspecificos { get; set; }
        public List<CuotaTabla> TablaAmortizacion { get; set; } = new();
    }

    public static class CalculadoraAvanzadaHelper
    {
        public static List<MetodoInteres> MetodosPorTipoTasa(TipoTasa tipo) => tipo switch
        {
            TipoTasa.Anual => new() { MetodoInteres.Frances, MetodoInteres.Aleman, MetodoInteres.Americano },
            TipoTasa.Flat => new() { MetodoInteres.FlatFijo },
            TipoTasa.Periodica => new() { MetodoInteres.Frances, MetodoInteres.Aleman, MetodoInteres.Americano, MetodoInteres.SoloInteres },
            _ => new() { MetodoInteres.Frances }
        };

        public static decimal CalcularTasaAnualEquivalente(decimal tasaPeriodica, FrecuenciaPago frecuencia, int diasManual = 30)
        {
            var periodosPorAnio = frecuencia switch
            {
                FrecuenciaPago.Diario => 365,
                FrecuenciaPago.Semanal => 52,
                FrecuenciaPago.Quincenal => 26,
                FrecuenciaPago.Mensual => 12,
                FrecuenciaPago.Manual => diasManual > 0 ? (int)Math.Ceiling(365.0 / diasManual) : 12,
                FrecuenciaPago.DiasEspecificos => 12,
                _ => 12
            };
            return tasaPeriodica * periodosPorAnio;
        }

        public static string GetTasaLabel(TipoTasa tipo) => tipo switch
        {
            TipoTasa.Anual => "Tasa de interés anual",
            TipoTasa.Flat => "Tasa flat (sobre monto total)",
            TipoTasa.Periodica => "Tasa por período",
            _ => "Tasa de interés"
        };

        public static string GetTasaAdornmentText(TipoTasa tipo) => tipo switch
        {
            TipoTasa.Anual => "% anual",
            TipoTasa.Flat => "% flat",
            TipoTasa.Periodica => "% por período",
            _ => "%"
        };

        public static string GetTasaHelperText(TipoTasa tipo) => tipo switch
        {
            TipoTasa.Anual => "Tasa efectiva anual que se aplicará al cálculo",
            TipoTasa.Flat => "Porcentaje fijo sobre el monto total del préstamo (ej: 10% = 10 sobre el monto)",
            TipoTasa.Periodica => "Porcentaje que se cobra por cada período de pago",
            _ => ""
        };

        public static int ObtenerPeriodosPorAnio(FrecuenciaPago frecuencia, int diasManual = 30, List<int>? diasEspecificos = null)
        {
            return frecuencia switch
            {
                FrecuenciaPago.Diario => 365,
                FrecuenciaPago.Semanal => 52,
                FrecuenciaPago.Quincenal => 26,
                FrecuenciaPago.Mensual => 12,
                FrecuenciaPago.Manual => diasManual > 0 ? (int)Math.Ceiling(365.0 / diasManual) : 12,
                FrecuenciaPago.DiasEspecificos => diasEspecificos?.Count > 0 ? (int)Math.Ceiling(365.0 / diasEspecificos.Average()) : 12,
                _ => 12
            };
        }

        public static decimal CalcularCuotaFrances(decimal monto, decimal tasaInteresAnual, int plazo, int periodosPorAnio)
        {
            if (plazo <= 0 || monto <= 0) return 0;
            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;
            if (tasaPeriodica == 0) return monto / plazo;
            var factor = (decimal)Math.Pow((double)(1 + tasaPeriodica), plazo);
            return factor == 1 ? monto / plazo : monto * tasaPeriodica * factor / (factor - 1);
        }

        public static decimal CalcularCuotaAleman(decimal monto, decimal tasaInteresAnual, int plazo, int periodosPorAnio)
        {
            if (plazo <= 0 || monto <= 0) return 0;
            var capitalFijo = monto / plazo;
            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;
            var primeraCuota = capitalFijo + monto * tasaPeriodica;
            return primeraCuota;
        }

        public static decimal CalcularCuotaAmericana(decimal monto, decimal tasaInteresAnual, int periodosPorAnio)
        {
            if (monto <= 0) return 0;
            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;
            return monto * tasaPeriodica;
        }

        public static decimal CalcularCuotaFlatFijo(decimal monto, decimal tasaInteresAnual, int plazo)
        {
            if (plazo <= 0 || monto <= 0) return 0;
            var totalInteres = monto * tasaInteresAnual / 100m;
            return (monto + totalInteres) / plazo;
        }

        public static decimal CalcularCuotaSoloInteres(decimal monto, decimal tasaInteresAnual, int periodosPorAnio)
        {
            return CalcularCuotaAmericana(monto, tasaInteresAnual, periodosPorAnio);
        }

        public static int CalcularPlazoPorCuota(decimal monto, decimal tasaInteresAnual, int periodosPorAnio, decimal cuotaDeseada, MetodoInteres metodo, TipoTasa tipoTasa = TipoTasa.Anual)
        {
            if (cuotaDeseada <= 0 || monto <= 0) return 0;
            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;

            return metodo switch
            {
                MetodoInteres.Frances => CalcularPlazoFrances(monto, tasaPeriodica, cuotaDeseada),
                MetodoInteres.Aleman => CalcularPlazoAleman(monto, tasaPeriodica, cuotaDeseada),
                MetodoInteres.FlatFijo => CalcularPlazoFlat(monto, tasaInteresAnual, cuotaDeseada),
                _ => 0
            };
        }

        private static int CalcularPlazoFlat(decimal monto, decimal tasaFlat, decimal cuotaDeseada)
        {
            var totalInteres = monto * tasaFlat / 100m;
            var cuotaCalculada = (monto + totalInteres) / 1m;
            if (cuotaDeseada >= cuotaCalculada) return 1;
            var plazo = (int)Math.Ceiling((monto + totalInteres) / cuotaDeseada);
            return plazo <= 0 ? 1 : plazo;
        }

        public static decimal CalcularCuotaMinima(decimal monto, decimal tasaInteres, int periodosPorAnio, MetodoInteres metodo, TipoTasa tipoTasa)
        {
            if (monto <= 0) return 0;
            return metodo switch
            {
                MetodoInteres.Frances => CalcularCuotaFrances(monto, tasaInteres, 2, periodosPorAnio),
                MetodoInteres.Aleman => CalcularCuotaAleman(monto, tasaInteres, 2, periodosPorAnio),
                MetodoInteres.FlatFijo => CalcularCuotaFlatFijo(monto, tasaInteres, 2),
                MetodoInteres.Americano => CalcularCuotaAmericana(monto, tasaInteres, periodosPorAnio),
                MetodoInteres.SoloInteres => CalcularCuotaSoloInteres(monto, tasaInteres, periodosPorAnio),
                _ => 0
            };
        }

        public static bool CuotaEsValida(decimal monto, decimal tasaInteres, int periodosPorAnio, decimal cuotaDeseada, MetodoInteres metodo, TipoTasa tipoTasa)
        {
            var cuotaMinima = CalcularCuotaMinima(monto, tasaInteres, periodosPorAnio, metodo, tipoTasa);
            return cuotaDeseada > cuotaMinima * 0.5m;
        }

        private static int CalcularPlazoFrances(decimal monto, decimal tasaPeriodica, decimal cuotaDeseada)
        {
            if (tasaPeriodica <= 0) return (int)Math.Ceiling(monto / cuotaDeseada);
            var factor = cuotaDeseada / (cuotaDeseada - monto * tasaPeriodica);
            if (factor <= 1) return 0;
            var n = Math.Log((double)factor) / Math.Log((double)(1 + tasaPeriodica));
            var plazoCalculado = (int)Math.Ceiling(n);
            return plazoCalculado <= 0 ? 1 : plazoCalculado;
        }

        private static int CalcularPlazoAleman(decimal monto, decimal tasaPeriodica, decimal cuotaDeseada)
        {
            var capitalFijo = monto * tasaPeriodica;
            if (cuotaDeseada <= capitalFijo) return 0;
            var n = monto / (cuotaDeseada - capitalFijo);
            return (int)Math.Ceiling(n);
        }

        public static ResultadoSimulacion Simular(
            decimal monto,
            decimal tasaInteres,
            int plazo,
            MetodoInteres metodo,
            FrecuenciaPago frecuencia,
            DateTime fechaInicio,
            TipoTasa tipoTasa = TipoTasa.Anual,
            int diasManual = 30,
            List<int>? diasEspecificos = null,
            decimal? cuotaDeseada = null,
            List<DayOfWeek>? diasExcluidos = null)
        {
            var periodosPorAnio = ObtenerPeriodosPorAnio(frecuencia, diasManual, diasEspecificos);

            decimal tasaPeriodica;
            decimal tasaAnualDisplay;

            switch (tipoTasa)
            {
                case TipoTasa.Flat:
                    tasaPeriodica = tasaInteres / 100m;
                    tasaAnualDisplay = tasaInteres;
                    break;
                case TipoTasa.Periodica:
                    tasaPeriodica = tasaInteres / 100m;
                    tasaAnualDisplay = CalcularTasaAnualEquivalente(tasaInteres, frecuencia, diasManual);
                    break;
                default:
                    tasaPeriodica = tasaInteres / 100m / periodosPorAnio;
                    tasaAnualDisplay = tasaInteres;
                    break;
            }

            var resultado = new ResultadoSimulacion
            {
                MontoPrestamo = monto,
                TasaInteres = tasaAnualDisplay,
                TasaOriginal = tasaInteres,
                TipoTasa = tipoTasa,
                Metodo = metodo,
                Frecuencia = frecuencia,
                FechaInicio = fechaInicio,
                CantidadCuotas = plazo,
                DiasExcluidos = diasExcluidos,
                DiasEspecificos = diasEspecificos,
                TablaAmortizacion = new List<CuotaTabla>()
            };

            if (cuotaDeseada.HasValue && cuotaDeseada.Value > 0 && metodo != MetodoInteres.Americano && metodo != MetodoInteres.SoloInteres)
            {
                plazo = CalcularPlazoPorCuota(monto, tasaAnualDisplay, periodosPorAnio, cuotaDeseada.Value, metodo, tipoTasa);
                resultado.CantidadCuotas = plazo;
            }

            if (plazo <= 0 || monto <= 0 || tasaInteres < 0)
                return resultado;

            decimal saldo = monto;
            decimal totalInteres = 0;
            var fechas = GenerarFechas(fechaInicio, frecuencia, plazo, diasManual, diasEspecificos, diasExcluidos);
            resultado.FechaFin = fechas.LastOrDefault();

            for (int i = 1; i <= plazo; i++)
            {
                decimal interes;
                decimal capital;
                decimal totalCuota;

                switch (metodo)
                {
                    case MetodoInteres.Frances:
                        var cuotaFija = CalcularCuotaFrances(monto, tasaAnualDisplay, plazo, periodosPorAnio);
                        interes = saldo * tasaPeriodica;
                        capital = cuotaFija - interes;
                        totalCuota = cuotaFija;
                        if (i == plazo)
                        {
                            capital = saldo;
                            totalCuota = capital + interes;
                        }
                        break;

                    case MetodoInteres.Aleman:
                        capital = monto / plazo;
                        interes = saldo * tasaPeriodica;
                        totalCuota = capital + interes;
                        break;

                    case MetodoInteres.Americano:
                        interes = saldo * tasaPeriodica;
                        capital = i == plazo ? saldo : 0;
                        totalCuota = capital + interes;
                        break;

                    case MetodoInteres.FlatFijo:
                        interes = monto * tasaInteres / 100m / plazo;
                        capital = monto / plazo;
                        totalCuota = capital + interes;
                        if (i == plazo)
                        {
                            capital = saldo;
                            totalCuota = capital + interes;
                        }
                        break;

                    case MetodoInteres.SoloInteres:
                        interes = saldo * tasaPeriodica;
                        capital = 0;
                        totalCuota = interes;
                        if (i == plazo)
                        {
                            capital = saldo;
                            totalCuota = capital + interes;
                        }
                        break;

                    default:
                        interes = saldo * tasaPeriodica;
                        capital = saldo;
                        totalCuota = saldo + interes;
                        break;
                }

                saldo -= capital;
                if (saldo < 0) saldo = 0;
                totalInteres += interes;

                resultado.TablaAmortizacion.Add(new CuotaTabla
                {
                    Numero = i,
                    Fecha = i - 1 < fechas.Count ? fechas[i - 1] : fechaInicio.AddDays(i * 30),
                    Capital = Math.Round(capital, 2),
                    Interes = Math.Round(interes, 2),
                    TotalCuota = Math.Round(totalCuota, 2),
                    SaldoRestante = Math.Round(saldo, 2)
                });
            }

            resultado.TotalIntereses = Math.Round(totalInteres, 2);
            resultado.TotalPagar = Math.Round(monto + totalInteres, 2);

            if (resultado.TablaAmortizacion.Count > 0)
            {
                resultado.CuotaMinima = resultado.TablaAmortizacion.Min(c => c.TotalCuota);
                resultado.CuotaMaxima = resultado.TablaAmortizacion.Max(c => c.TotalCuota);

                if (metodo == MetodoInteres.Frances)
                    resultado.CuotaMensual = resultado.TablaAmortizacion.First().TotalCuota;
                else
                    resultado.CuotaMensual = resultado.TablaAmortizacion.Average(c => c.TotalCuota);
            }

            return resultado;
        }

        private static List<DateTime> GenerarFechas(DateTime inicio, FrecuenciaPago frecuencia, int cantidad, int diasManual, List<int>? diasEspecificos, List<DayOfWeek>? diasExcluidos = null)
        {
            var fechas = new List<DateTime>();
            var fechaActual = inicio;
            var maxIteraciones = cantidad * 10;
            var iteraciones = 0;

            while (fechas.Count < cantidad && iteraciones < maxIteraciones)
            {
                iteraciones++;

                if (frecuencia == FrecuenciaPago.Diario && diasExcluidos is { Count: > 0 })
                {
                    while (diasExcluidos.Contains(fechaActual.DayOfWeek))
                        fechaActual = fechaActual.AddDays(1);
                }

                fechas.Add(fechaActual);

                fechaActual = frecuencia switch
                {
                    FrecuenciaPago.Diario => fechaActual.AddDays(1),
                    FrecuenciaPago.Semanal => fechaActual.AddDays(7),
                    FrecuenciaPago.Quincenal => fechaActual.AddDays(15),
                    FrecuenciaPago.Mensual => fechaActual.AddMonths(1),
                    FrecuenciaPago.Manual => fechaActual.AddDays(diasManual > 0 ? diasManual : 30),
                    FrecuenciaPago.DiasEspecificos => SiguienteDiaEspecifico(fechaActual, diasEspecificos),
                    _ => fechaActual.AddMonths(1)
                };
            }

            return fechas;
        }

        private static DateTime SiguienteDiaEspecifico(DateTime fechaActual, List<int>? diasEspecificos)
        {
            if (diasEspecificos == null || diasEspecificos.Count == 0)
                return fechaActual.AddDays(30);

            var diasOrdenados = diasEspecificos.OrderBy(d => d).ToList();
            var diaActual = fechaActual.Day;

            foreach (var dia in diasOrdenados)
            {
                if (dia > diaActual)
                {
                    var fechaCandidata = new DateTime(fechaActual.Year, fechaActual.Month, Math.Min(dia, DateTime.DaysInMonth(fechaActual.Year, fechaActual.Month)));
                    if (fechaCandidata > fechaActual) return fechaCandidata;
                }
            }

            var siguienteMes = fechaActual.AddMonths(1);
            var primerDia = Math.Min(diasOrdenados.First(), DateTime.DaysInMonth(siguienteMes.Year, siguienteMes.Month));
            return new DateTime(siguienteMes.Year, siguienteMes.Month, primerDia);
        }
    }
}
