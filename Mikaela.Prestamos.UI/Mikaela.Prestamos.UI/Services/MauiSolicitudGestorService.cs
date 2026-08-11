using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Crea la solicitud de crédito online si hay conexión; si no, la persiste en SQLite
    /// (SolicitudCreditoLocal), la encola para sincronizar y registra la trazabilidad.
    /// </summary>
    public class MauiSolicitudGestorService : ISolicitudGestorService
    {
        private readonly IConnectivityMonitor _connectivity;
        private readonly ISolicitudCreditoService _solicitudApi;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IGestorActividadService _actividad;
        private readonly IAuthService _auth;

        public MauiSolicitudGestorService(
            IConnectivityMonitor connectivity,
            ISolicitudCreditoService solicitudApi,
            IDbContextFactory<LocalDbContext> dbFactory,
            IGestorActividadService actividad,
            IAuthService auth)
        {
            _connectivity = connectivity;
            _solicitudApi = solicitudApi;
            _dbFactory = dbFactory;
            _actividad = actividad;
            _auth = auth;
        }

        public async Task<SolicitudGestorResult> CrearAsync(CreateSolicitudCreditoRequest request)
        {
            if (_connectivity.IsOnline)
            {
                try
                {
                    var creada = await _solicitudApi.CreateAsync(request);
                    if (creada is not null)
                    {
                        await RegistrarTrazaAsync(request, creada.CodigoSolicitud);
                        return new SolicitudGestorResult
                        {
                            Id = creada.Id,
                            CodigoSolicitud = creada.CodigoSolicitud,
                            EsOffline = false,
                        };
                    }
                }
                catch
                {
                    // Si el servidor no responde, caer a modo offline sin perder el trabajo del gestor.
                }
            }

            return await GuardarOfflineAsync(request);
        }

        private async Task<SolicitudGestorResult> GuardarOfflineAsync(CreateSolicitudCreditoRequest request)
        {
            var user = await _auth.GetCurrentUserAsync();

            var solicitud = new SolicitudCreditoLocal
            {
                Id = Guid.NewGuid(),
                TipoOperacion = request.TipoOperacion ?? "Nuevo",
                ClienteId = request.ClienteId,
                PrestamoId = request.PrestamoId,
                NombreSolicitante = request.NombreSolicitante,
                TipoDocumentoId = request.TipoDocumentoId,
                NumeroDocumento = request.NumeroDocumento,
                Direccion = request.Direccion,
                Telefono = request.Telefono,
                Email = request.Email,
                EstadoCivil = request.EstadoCivil,
                TiempoResidencia = request.TiempoResidencia,
                Latitud = request.Latitud,
                Longitud = request.Longitud,
                NombreConyugue = request.NombreConyugue,
                TelefonoConyugue = request.TelefonoConyugue,
                TieneNegocio = request.TieneNegocio,
                NombreNegocio = request.NombreNegocio,
                AntiguedadNegocioMeses = request.AntiguedadNegocioMeses,
                DireccionNegocio = request.DireccionNegocio,
                TelefonoNegocio = request.TelefonoNegocio,
                LatitudNegocio = request.LatitudNegocio,
                LongitudNegocio = request.LongitudNegocio,
                MontoSolicitado = request.MontoSolicitado,
                TipoCuotaId = request.TipoCuotaId,
                Plazo = request.Plazo,
                TasaInteres = request.TasaInteres,
                TipoTasa = request.TipoTasa,
                MetodoInteres = request.MetodoInteres,
                FrecuenciaPago = request.FrecuenciaPago,
                DiasExcluidosJson = request.DiasExcluidosJson,
                DiasEspecificosJson = request.DiasEspecificosJson,
                MonedaId = request.MonedaId,
                TipoPrestamoId = request.TipoPrestamoId,
                GestorId = request.GestorId ?? user?.UserId.ToString(),
                FirmaBase64 = request.FirmaBase64,
                Estado = "Pendiente",
                UpdatedAt = DateTime.UtcNow,
            };

            await using var db = await _dbFactory.CreateDbContextAsync();

            db.SolicitudesCreditoLocal.Add(solicitud);
            db.SyncQueue.Add(new SyncQueueItem
            {
                Id = Guid.NewGuid(),
                EntityType = "SolicitudCredito",
                EntityId = solicitud.Id,
                Operation = "Create",
                PayloadJson = string.Empty,
                Priority = 2,
            });

            await db.SaveChangesAsync();

            await RegistrarTrazaAsync(request, null);

            return new SolicitudGestorResult
            {
                Id = solicitud.Id,
                EsOffline = true,
            };
        }

        private async Task RegistrarTrazaAsync(CreateSolicitudCreditoRequest request, string? codigo)
        {
            var notas = $"Solicitud de crédito por {request.MontoSolicitado:N2}";
            if (!string.IsNullOrWhiteSpace(codigo))
                notas = $"{codigo} | {notas}";
            if (!string.IsNullOrWhiteSpace(request.NumeroDocumento))
                notas += $" | Doc: {request.NumeroDocumento}";

            await _actividad.RegistrarAsync(new RegistrarActividadGestorRequest
            {
                TipoGestionNombre = "Solicitud de Crédito",
                PrestamoId = request.PrestamoId,
                FechaGestion = DateTime.Now,
                Resultado = "Registrada",
                Notas = notas,
                PersonaContacto = request.NombreSolicitante,
                FirmaBase64 = request.FirmaBase64,
                Latitud = request.Latitud,
                Longitud = request.Longitud,
                Monto = request.MontoSolicitado,
            });
        }
    }
}
