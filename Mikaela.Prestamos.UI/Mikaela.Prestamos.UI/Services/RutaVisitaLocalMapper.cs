using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Services
{
    public static class RutaVisitaLocalMapper
    {
        public static RutaVisitaDto ToDto(RutaLocal ruta)
        {
            return new RutaVisitaDto
            {
                Id = ruta.ServerRutaId ?? ruta.Id,
                GestorId = ruta.GestorId,
                GestorNombre = ruta.GestorNombre,
                Nombre = ruta.Nombre,
                Fecha = ruta.Fecha,
                EstadoRutaNombre = ruta.EstadoRutaNombre,
                EsRutaCobroAutomatica = ruta.EsRutaCobroAutomatica,
                CreatedAt = ruta.UpdatedAt,
                Visitas = ruta.Visitas.OrderBy(v => v.Orden).Select(ToDto).ToList()
            };
        }

        public static AgendaGestionDto ToDto(VisitaLocal v)
        {
            return new AgendaGestionDto
            {
                Id = v.ServerVisitaId ?? v.Id,
                RutaVisitaId = v.RutaLocalId,
                GestionCobranzaId = v.GestionCobranzaId,
                GestionClienteId = v.GestionClienteId,
                PrestamoId = v.PrestamoId,
                GestorId = v.Ruta?.GestorId ?? string.Empty,
                FechaProgramada = v.FechaProgramada,
                FechaRealizada = v.FechaRealizada,
                FechaInicio = v.FechaInicio,
                FechaFin = v.FechaFin,
                EstadoAgendaNombre = v.EstadoAgendaNombre,
                TipoVisitaNombre = v.TipoVisitaNombre,
                TipoVisitaId = v.TipoVisitaId ?? Guid.Empty,
                Latitud = v.LatitudInicio,
                Longitud = v.LongitudInicio,
                LatitudFin = v.LatitudFin,
                LongitudFin = v.LongitudFin,
                Notas = v.Notas,
                Resultado = v.Resultado,
                PersonaContacto = v.PersonaContacto,
                FirmaBase64 = v.FirmaBase64,
                EvidenciaFotografica = v.EvidenciaFotografica,
                DentroGeocerca = v.DentroGeocerca,
                DistanciaGeocercaMts = v.DistanciaGeocercaMts,
                DuracionMinutos = v.DuracionMinutos,
                PagoId = v.Pago?.ServerPagoId ?? v.Pago?.Id,
                ClienteNombre = v.ClienteNombre,
                DireccionCliente = v.DireccionCliente,
                TelefonoCliente = v.TelefonoCliente,
                Registros = new List<RegistroGestionDto>()
            };
        }

        public static void UpdateFromDto(RutaLocal local, RutaVisitaDto dto)
        {
            local.ServerRutaId = dto.Id;
            local.Nombre = dto.Nombre ?? local.Nombre;
            local.Fecha = dto.Fecha;
            local.GestorId = dto.GestorId;
            local.GestorNombre = dto.GestorNombre;
            local.EstadoRutaNombre = dto.EstadoRutaNombre;
            local.EsRutaCobroAutomatica = dto.EsRutaCobroAutomatica;
            local.IsSynced = true;
            local.UpdatedAt = DateTime.UtcNow;
        }

        public static VisitaLocal FromDto(AgendaGestionDto dto, Guid rutaLocalId, int orden)
        {
            return new VisitaLocal
            {
                Id = Guid.NewGuid(),
                ServerVisitaId = dto.Id,
                RutaLocalId = rutaLocalId,
                GestionCobranzaId = dto.GestionCobranzaId,
                GestionClienteId = dto.GestionClienteId,
                PrestamoId = dto.PrestamoId,
                ClienteNombre = dto.ClienteNombre,
                DireccionCliente = dto.DireccionCliente,
                TelefonoCliente = dto.TelefonoCliente,
                Orden = orden,
                FechaProgramada = dto.FechaProgramada,
                FechaInicio = dto.FechaInicio,
                FechaFin = dto.FechaFin,
                FechaRealizada = dto.FechaRealizada,
                EstadoAgendaNombre = dto.EstadoAgendaNombre,
                TipoVisitaNombre = dto.TipoVisitaNombre,
                TipoVisitaId = dto.TipoVisitaId,
                LatitudInicio = dto.Latitud,
                LongitudInicio = dto.Longitud,
                LatitudFin = dto.LatitudFin,
                LongitudFin = dto.LongitudFin,
                Notas = dto.Notas,
                Resultado = dto.Resultado,
                PersonaContacto = dto.PersonaContacto,
                FirmaBase64 = dto.FirmaBase64,
                EvidenciaFotografica = dto.EvidenciaFotografica,
                DentroGeocerca = dto.DentroGeocerca,
                DistanciaGeocercaMts = dto.DistanciaGeocercaMts,
                DuracionMinutos = dto.DuracionMinutos,
                IsSynced = true,
                UpdatedAt = DateTime.UtcNow
            };
        }
    }
}
