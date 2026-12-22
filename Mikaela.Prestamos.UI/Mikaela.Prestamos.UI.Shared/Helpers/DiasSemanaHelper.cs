namespace Mikaela.Prestamos.UI.Shared.Helpers
{
    /// <summary>
    /// Convenciones de días de la semana para los "días que no se cobra".
    /// Misma lectura tolerante que AmortizacionHelper.LeerDiasNoCobro en el servidor:
    /// acepta JSON de números o de textos y listas separadas por comas, normaliza
    /// 7 a 0 (convención ISO donde 7 = domingo) e ignora valores fuera de 0..6.
    /// </summary>
    public static class DiasSemanaHelper
    {
        public static readonly string[] Nombres =
        {
            "Domingo", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado",
        };

        public static List<int> LeerDias(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return new List<int>();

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

        public static string Nombre(int dia)
            => dia >= 0 && dia < Nombres.Length ? Nombres[dia] : dia.ToString();

        /// <summary>Texto amable para mostrar en pantalla, p. ej. "Domingo, Sábado".</summary>
        public static string Describir(IEnumerable<int> dias)
        {
            var lista = dias.OrderBy(d => d).ToList();
            return lista.Count == 0
                ? "sin exclusión (cobra todos los días)"
                : string.Join(", ", lista.Select(Nombre));
        }
    }
}
