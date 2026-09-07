using System.ComponentModel.DataAnnotations;

namespace Mikaela.Prestamos.UI.Data.Entities
{
    public class CuotaPrestamoLocal
    {
        [Key]
        public Guid Id { get; set; }

        public Guid PrestamoLocalId { get; set; }
        public PrestamoLocal? Prestamo { get; set; }

        public int NumeroCuota { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal Capital { get; set; }
        public decimal Interes { get; set; }
        public decimal SaldoRestante { get; set; }

        /// <summary>Pendiente, Parcial, Pagada, Vencida.</summary>
        public string EstadoCuotaNombre { get; set; } = "Pendiente";
    }
}