using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class Consecutivo : TenantEntity
    {
        public string Codigo { get; set; } = string.Empty;
        public string? Entidad { get; set; }
        public string? Prefijo { get; set; }
        public string? Sufijo { get; set; }
        public int Longitud { get; set; }
        public int ValorActual { get; set; }

        public string SiguienteValor =>
            $"{Prefijo ?? ""}{FormatearValor(ValorActual + 1)}{Sufijo ?? ""}";

        private string FormatearValor(int valor) =>
            valor.ToString($"D{Longitud}");
    }
}
