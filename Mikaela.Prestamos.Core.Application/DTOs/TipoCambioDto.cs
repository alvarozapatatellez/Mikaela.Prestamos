namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class TipoCambioDto
    {
        public Guid Id { get; set; }
        public Guid MonedaOrigenId { get; set; }
        public string MonedaOrigenCodigo { get; set; } = string.Empty;
        public string MonedaOrigenNombre { get; set; } = string.Empty;
        public Guid MonedaDestinoId { get; set; }
        public string MonedaDestinoCodigo { get; set; } = string.Empty;
        public string MonedaDestinoNombre { get; set; } = string.Empty;
        public decimal Tasa { get; set; }
        public DateOnly FechaInicio { get; set; }
        public DateOnly? FechaFin { get; set; }
    }

    public class CreateTipoCambioRequest
    {
        public Guid MonedaOrigenId { get; set; }
        public Guid MonedaDestinoId { get; set; }
        public decimal Tasa { get; set; }
        public DateOnly FechaInicio { get; set; }
        public DateOnly? FechaFin { get; set; }
    }

    public class UpdateTipoCambioRequest
    {
        public decimal Tasa { get; set; }
        public DateOnly FechaInicio { get; set; }
        public DateOnly? FechaFin { get; set; }
    }

    public class ConversionRequest
    {
        public Guid MonedaOrigenId { get; set; }
        public Guid MonedaDestinoId { get; set; }
        public decimal Monto { get; set; }
    }

    public class ConversionResultDto
    {
        public Guid MonedaOrigenId { get; set; }
        public string MonedaOrigenCodigo { get; set; } = string.Empty;
        public Guid MonedaDestinoId { get; set; }
        public string MonedaDestinoCodigo { get; set; } = string.Empty;
        public decimal Tasa { get; set; }
        public decimal MontoOriginal { get; set; }
        public decimal MontoConvertido { get; set; }
        public string Fuente { get; set; } = string.Empty;
    }
}
