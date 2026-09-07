namespace Mikaela.Prestamos.UI.Shared.Models.DTOs
{
    public enum CarteraEstadoCliente
    {
        SinInformacion = 0,
        AlDia = 1,
        MoraCorriente = 2,
        Vencido = 3,
        Saldado = 4
    }

    /// <summary>
    /// Estado calculado de un cliente dentro de una ruta, derivado del plan de pagos
    /// del préstamo (corte local o remoto). Se usa para el filtro de estados y la
    /// tarjeta compacta del gestor.
    /// </summary>
    public class CarteraEstadoDto
    {
        public CarteraEstadoCliente Estado { get; set; }
        public string EstadoNombre { get; set; } = string.Empty;

        /// <summary>Primera cuota impaga (la más antigua sin pagar).</summary>
        public PlanPagoDto? CuotaImpaga { get; set; }

        /// <summary>Número de cuotas con mora (vencidas o pendientes fuera de gracia).</summary>
        public int CuotasEnMora { get; set; }

        /// <summary>Monto acumulado de cuotas con mora.</summary>
        public decimal MontoEnMora { get; set; }

        /// <summary>Días de atraso de la primera cuota impaga (0 si no hay mora).</summary>
        public int DiasVencido { get; set; }

        /// <summary>Total de cuotas pendientes o parciales.</summary>
        public int CuotasPendientes { get; set; }
    }
}