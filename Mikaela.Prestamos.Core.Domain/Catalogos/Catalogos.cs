namespace Mikaela.Prestamos.Core.Domain.Catalogos
{
    public class TipoDocumento : CatalogoBase { }
    public class TipoPersona : CatalogoBase { }
    public class EstadoSolicitud : CatalogoBase { }
    public class EstadoPrestamo : CatalogoBase { }
    public class EstadoCuota : CatalogoBase { }
    public class MetodoPago : CatalogoBase { }
    public class EstadoGestionCobranza : CatalogoBase { }
    public class TipoGestion : CatalogoBase
    {
        /// <summary>
        /// Indica si la actividad está disponible para seleccionarse al completar una visita.
        /// </summary>
        public bool ActivaParaVisita { get; set; } = true;
    }
    public class EstadoAgenda : CatalogoBase { }
    public class TipoAcceso : CatalogoBase { }
    public class TipoVisita : CatalogoBase { }
    public class EstadoRuta : CatalogoBase { }
    public class TipoCuota : CatalogoBase
    {
        /// <summary>
        /// Cantidad de días entre cada cuota (ej: 7 para semanal, 15 para quincenal).
        /// </summary>
        public int DiasPeriodo { get; set; }

        /// <summary>
        /// Cantidad de períodos de pago que tiene un año para este tipo de cuota (ej: 52 para semanal).
        /// </summary>
        public int PeriodosPorAnio { get; set; }
    }
}
