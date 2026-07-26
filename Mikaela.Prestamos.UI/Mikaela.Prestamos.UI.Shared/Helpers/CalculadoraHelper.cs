namespace Mikaela.Prestamos.UI.Shared.Helpers
{
    public static class CalculadoraHelper
    {
        public static decimal CalcularCuotaFija(decimal monto, decimal tasaInteresAnual, int plazo, int periodosPorAnio)
        {
            if (plazo <= 0) return 0;
            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;
            if (tasaPeriodica == 0) return monto / plazo;
            var factor = (decimal)Math.Pow((double)(1 + tasaPeriodica), plazo);
            return factor == 1 ? monto / plazo : monto * tasaPeriodica * factor / (factor - 1);
        }

        public static int CalcularPlazoPorCuotaFija(decimal monto, decimal tasaInteresAnual, int periodosPorAnio, decimal cuotaDeseada)
        {
            if (cuotaDeseada <= 0 || monto <= 0) return 0;
            var tasaPeriodica = tasaInteresAnual / 100m / periodosPorAnio;
            if (tasaPeriodica <= 0) return (int)Math.Ceiling(monto / cuotaDeseada);
            var factor = cuotaDeseada / (cuotaDeseada - monto * tasaPeriodica);
            if (factor <= 1) return 0;
            var n = Math.Log((double)factor) / Math.Log((double)(1 + tasaPeriodica));
            var plazoCalculado = (int)Math.Ceiling(n);
            return plazoCalculado <= 0 ? 1 : plazoCalculado;
        }
    }
}