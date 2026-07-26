namespace Mikaela.Prestamos.Core.Application.DTOs
{
    public class TipoCuotaDto
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int DiasPeriodo { get; set; }
        public int PeriodosPorAnio { get; set; }
    }
}
