using System.Text.Json;

namespace Mikaela.Prestamos.Core.Application.Helpers
{
    /// <summary>
    /// Valores de calculo que rigen la creacion de prestamos. Vienen de ParametrosGenerales,
    /// uno por empresa, y son los mismos que usa la carga de cartera:
    ///   Cartera.ModeloAmortizacion, Cartera.MetodoInteres, Cartera.TipoTasa.
    ///
    /// El modelo manda. En "informal" el interes es fijo sobre el monto total y la cuota es
    /// (capital + interes) / numero de pagos; eso es exactamente el metodo 4 (flat fijo) con
    /// tasa flat (2), asi que se usa esa pareja en vez de duplicar la formula.
    ///
    /// Numeracion (la misma en AmortizacionHelper y en la calculadora de la app):
    ///   MetodoInteres: 1 Frances, 2 Aleman, 3 Americano, 4 Flat fijo, 5 Solo interes.
    ///   TipoTasa: 1 Anual, 2 Flat, 3 Periodica.
    ///
    /// La interfaz lee los mismos parámetros con IParametroGeneralService y usa
    /// Mikaela.Prestamos.UI.Shared/Helpers/CalculadoraAvanzadaHelper.cs, que comparte
    /// esta numeración; no se duplica la resolución porque el servidor la aplica igual
    /// aunque el cliente envíe otros valores.
    /// </summary>
    public static class ParametrosCalculo
    {
        public const string ClaveModeloAmortizacion = "Cartera.ModeloAmortizacion";
        public const string ClaveMetodoInteres = "Cartera.MetodoInteres";
        public const string ClaveTipoTasa = "Cartera.TipoTasa";
        public const string ClaveTasasDisponibles = "Solicitud.TasasDisponibles";

        public const int MetodoFlatFijo = 4;
        public const int TipoTasaFlat = 2;

        /// <summary>Todo lo que no sea "sistema" (o sus sinonimos) se calcula como informal.</summary>
        public static bool EsModeloInformal(string? modeloAmortizacion)
        {
            var modelo = modeloAmortizacion?.Trim().ToLowerInvariant();
            return modelo is not ("sistema" or "formal" or "sistematizado");
        }

        public static (int MetodoInteres, int TipoTasa) Resolver(
            string? modeloAmortizacion, string? metodoInteres, string? tipoTasa)
        {
            if (EsModeloInformal(modeloAmortizacion))
                return (MetodoFlatFijo, TipoTasaFlat);

            var metodo = Entero(metodoInteres) ?? 1;
            if (metodo < 1 || metodo > 5)
                metodo = 1;

            var tipo = Entero(tipoTasa) ?? 1;
            if (tipo < 1 || tipo > 3)
                tipo = 1;

            // El metodo 4 calcula el interes sobre el monto total (tasa flat) y los demas
            // metodos no son validos con tasa flat.
            if (metodo == MetodoFlatFijo)
                tipo = TipoTasaFlat;
            else if (tipo == TipoTasaFlat)
                metodo = MetodoFlatFijo;

            return (metodo, tipo);
        }

        /// <summary>
        /// Lista de tasas de un parametro o de una regla por clasificacion. Acepta un JSON array
        /// con textos o numeros: ["18.00","21.00"] o [18, 21]. Si no se puede leer devuelve vacio.
        /// </summary>
        public static List<decimal> LeerTasas(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return new List<decimal>();

            try
            {
                using var documento = JsonDocument.Parse(valor);
                if (documento.RootElement.ValueKind != JsonValueKind.Array)
                    return new List<decimal>();

                var tasas = new List<decimal>();
                foreach (var elemento in documento.RootElement.EnumerateArray())
                {
                    var texto = elemento.ValueKind == JsonValueKind.String
                        ? elemento.GetString()
                        : elemento.ToString();

                    if (decimal.TryParse(texto, System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.InvariantCulture, out var tasa) && tasa > 0)
                        tasas.Add(tasa);
                }

                return tasas.Distinct().OrderBy(t => t).ToList();
            }
            catch (JsonException)
            {
                return new List<decimal>();
            }
        }

        /// <summary>Con lista vacia no hay contra que validar.</summary>
        public static bool EsTasaDisponible(decimal tasa, IReadOnlyCollection<decimal> tasasDisponibles)
            => tasasDisponibles.Count == 0 || tasasDisponibles.Any(t => Math.Abs(t - tasa) < 0.005m);

        private static int? Entero(string? valor)
            => int.TryParse(valor?.Trim(), out var numero) ? numero : null;
    }
}
