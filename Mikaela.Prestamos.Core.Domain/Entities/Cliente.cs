using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using NetTopologySuite.Geometries;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class Cliente : TenantEntity
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public Point? Ubicacion { get; set; }
        public int? RadioGeocercaMts { get; set; }

        public Guid TipoDocumentoId { get; set; }
        public TipoDocumento TipoDocumento { get; set; } = null!;

        public Guid TipoPersonaId { get; set; }
        public TipoPersona TipoPersona { get; set; } = null!;

        public bool EsNacional { get; set; } = true;

        public Guid? ClasificacionId { get; set; }
        public ClasificacionCliente? Clasificacion { get; set; }

        public string? GestorId { get; set; }

        public ICollection<SolicitudPrestamo> Solicitudes { get; set; } = new List<SolicitudPrestamo>();
        public ICollection<Prestamo> Prestamos { get; set; } = new List<Prestamo>();
        public ICollection<GestionCliente> Gestiones { get; set; } = new List<GestionCliente>();

        /// <summary>
        /// Documentos personales del cliente (cedula, selfie, ...): siempre
        /// disponibles, vengan de la solicitud que vengan.
        /// </summary>
        public ICollection<ClienteDocumento> Documentos { get; set; } = new List<ClienteDocumento>();
    }
}
