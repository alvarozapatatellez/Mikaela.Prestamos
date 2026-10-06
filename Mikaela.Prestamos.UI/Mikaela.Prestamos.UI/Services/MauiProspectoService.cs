using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Persiste un cliente prospecto en SQLite (offline-first), lo encola como ClienteProspecto
    /// para sincronizar y registra la actividad "Captación de Cliente" en la trazabilidad.
    /// </summary>
    public class MauiProspectoService : IProspectoService
    {
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IGestorActividadService _actividad;

        public MauiProspectoService(
            IDbContextFactory<LocalDbContext> dbFactory,
            IGestorActividadService actividad)
        {
            _dbFactory = dbFactory;
            _actividad = actividad;
        }

        public async Task<Guid> GuardarAsync(RegistrarProspectoRequest request)
        {
            var prospecto = new ClienteProspectoLocal
            {
                Id = Guid.NewGuid(),
                NombreCompleto = request.NombreCompleto,
                TipoDocumentoId = request.TipoDocumentoId,
                TipoDocumentoNombre = request.TipoDocumentoNombre,
                NumeroDocumento = request.NumeroDocumento,
                TipoPersonaId = request.TipoPersonaId,
                Telefono = request.Telefono,
                Email = request.Email,
                Direccion = request.Direccion,
                Latitud = request.Latitud,
                Longitud = request.Longitud,
                EsNacional = request.EsNacional,
                FotoDocumentoBase64 = request.FotoDocumentoBase64,
                FotoLocalBase64 = request.FotoLocalBase64,
                Estado = "Pendiente",
                UpdatedAt = DateTime.UtcNow,
            };

            await using var db = await _dbFactory.CreateDbContextAsync();

            db.ClientesProspecto.Add(prospecto);
            db.SyncQueue.Add(new SyncQueueItem
            {
                Id = Guid.NewGuid(),
                EntityType = "ClienteProspecto",
                EntityId = prospecto.Id,
                Operation = "Create",
                PayloadJson = string.Empty,
                Priority = 2,
            });

            await db.SaveChangesAsync();

            await _actividad.RegistrarAsync(new RegistrarActividadGestorRequest
            {
                TipoGestionNombre = "Captación de Cliente",
                ClienteProspectoId = prospecto.Id,
                FechaGestion = DateTime.UtcNow,
                Resultado = "Captado",
                Notas = $"Prospecto: {prospecto.NombreCompleto} ({prospecto.NumeroDocumento})",
                PersonaContacto = prospecto.NombreCompleto,
                EvidenciaFotografica = prospecto.FotoDocumentoBase64,
                Latitud = prospecto.Latitud,
                Longitud = prospecto.Longitud,
            });

            // La foto del local (fachada) no cabe en la evidencia de la actividad principal,
            // así que se registra como una segunda actividad de captación para que ambas
            // fotos viajen al servidor por el canal de registro de gestión.
            if (!string.IsNullOrWhiteSpace(prospecto.FotoLocalBase64))
            {
                await _actividad.RegistrarAsync(new RegistrarActividadGestorRequest
                {
                    TipoGestionNombre = "Captación de Cliente",
                    ClienteProspectoId = prospecto.Id,
                    FechaGestion = DateTime.UtcNow,
                    Resultado = "Captado",
                    Notas = $"Foto del local: {prospecto.NombreCompleto} ({prospecto.NumeroDocumento})",
                    PersonaContacto = prospecto.NombreCompleto,
                    EvidenciaFotografica = prospecto.FotoLocalBase64,
                    Latitud = prospecto.Latitud,
                    Longitud = prospecto.Longitud,
                });
            }

            return prospecto.Id;
        }
    }
}
