namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class CierreDiarioDto
    {
        public Guid Id { get; set; }
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public DateTime FechaCierre { get; set; }
        public decimal MontoRecaudado { get; set; }
        public decimal MontoPrestado { get; set; }
        public decimal Diferencia { get; set; }
        public int CantidadCobros { get; set; }
        public int CantidadGestiones { get; set; }
        public int CantidadSolicitudes { get; set; }
        public int CantidadCaptaciones { get; set; }
        public int CantidadDesembolsos { get; set; }
        public string? Observaciones { get; set; }
        public string Estado { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class UpsertCierreDiarioRequest
    {
        /// <summary>Opcional: si viene vacío se usa el usuario autenticado (AuthUserId del gestor).</summary>
        public string? GestorId { get; set; }

        public DateTime FechaCierre { get; set; }
        public decimal MontoRecaudado { get; set; }
        public decimal MontoPrestado { get; set; }
        public decimal Diferencia { get; set; }
        public int CantidadCobros { get; set; }
        public int CantidadGestiones { get; set; }
        public int CantidadSolicitudes { get; set; }
        public int CantidadCaptaciones { get; set; }
        public int CantidadDesembolsos { get; set; }
        public string? Observaciones { get; set; }
        public string Estado { get; set; } = "Abierto";
    }

    /// <summary>Totalización mensual por gestor, calculada a partir de los cierres diarios.</summary>
    public class ResumenCierreMensualDto
    {
        public string GestorId { get; set; } = string.Empty;
        public string GestorNombre { get; set; } = string.Empty;
        public int Anio { get; set; }
        public int Mes { get; set; }
        public int DiasConCierre { get; set; }
        public decimal MontoRecaudado { get; set; }
        public decimal MontoPrestado { get; set; }
        public decimal Diferencia { get; set; }
        public int CantidadCobros { get; set; }
        public int CantidadGestiones { get; set; }
        public int CantidadSolicitudes { get; set; }
        public int CantidadCaptaciones { get; set; }
        public int CantidadDesembolsos { get; set; }
    }
}
