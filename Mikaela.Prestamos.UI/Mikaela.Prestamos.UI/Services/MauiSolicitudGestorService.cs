using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;
using System.Text.Json;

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
        {            if (_connectivity.IsOnline)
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
                catch (Exception ex)
                {
                    // El servidor rechazó la solicitud o no respondió: guardar el trabajo
                    // del gestor en el dispositivo dejando registro del motivo para
                    // que lo vea en vez de que la solicitud "se quede pegada".
                    return await GuardarOfflineAsync(request, ex.Message);
                }
            }

            return await GuardarOfflineAsync(request);
        }

        private async Task<SolicitudGestorResult> GuardarOfflineAsync(CreateSolicitudCreditoRequest request, string? errorServidor = null)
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
                EsAsalariado = request.EsAsalariado,
                Empleador = request.Empleador,
                Puesto = request.Puesto,
                AntiguedadEmpleoMeses = request.AntiguedadEmpleoMeses,
                SalarioMensual = request.SalarioMensual,
                TelefonoEmpleo = request.TelefonoEmpleo,
                DiaCobro = request.DiaCobro,
                MontoSolicitado = request.MontoSolicitado,
                TipoCuotaId = request.TipoCuotaId,
                Plazo = request.Plazo,
                TasaInteres = request.TasaInteres,
                TipoTasa = request.TipoTasa,
                MetodoInteres = request.MetodoInteres,
                FrecuenciaPago = request.FrecuenciaPago,
                FechaInicioEstimada = request.FechaInicioEstimada,
                DiasExcluidosJson = request.DiasExcluidosJson,
                DiasEspecificosJson = request.DiasEspecificosJson,
                MonedaId = request.MonedaId,
                TipoPrestamoId = request.TipoPrestamoId,
                GestorId = request.GestorId ?? user?.UserId.ToString(),
                FirmaBase64 = request.FirmaBase64,
                BienesGarantiaJson = request.BienesGarantia.Count > 0 ? JsonSerializer.Serialize(request.BienesGarantia) : null,
                DocumentosJson = request.Documentos.Count > 0 ? JsonSerializer.Serialize(request.Documentos) : null,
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
                ErrorServidor = errorServidor,
            };
        }

        /// <summary>
        /// Actualiza una solicitud local pendiente de sincronizar con los datos del
        /// formulario y la vuelve a encolar para reintentar la subida.
        /// </summary>
        public async Task<bool> ActualizarLocalAsync(Guid id, CreateSolicitudCreditoRequest request)
        {
            var user = await _auth.GetCurrentUserAsync();

            await using var db = await _dbFactory.CreateDbContextAsync();
            var solicitud = await db.SolicitudesCreditoLocal.FirstOrDefaultAsync(s => s.Id == id);
            if (solicitud is null)
                return false;

            solicitud.TipoOperacion = request.TipoOperacion ?? solicitud.TipoOperacion;
            solicitud.ClienteId = request.ClienteId;
            solicitud.PrestamoId = request.PrestamoId;
            solicitud.NombreSolicitante = request.NombreSolicitante;
            solicitud.TipoDocumentoId = request.TipoDocumentoId;
            solicitud.NumeroDocumento = request.NumeroDocumento;
            solicitud.Direccion = request.Direccion;
            solicitud.Telefono = request.Telefono;
            solicitud.Email = request.Email;
            solicitud.EstadoCivil = request.EstadoCivil;
            solicitud.TiempoResidencia = request.TiempoResidencia;
            solicitud.Latitud = request.Latitud;
            solicitud.Longitud = request.Longitud;
            solicitud.NombreConyugue = request.NombreConyugue;
            solicitud.TelefonoConyugue = request.TelefonoConyugue;
            solicitud.TieneNegocio = request.TieneNegocio;
            solicitud.NombreNegocio = request.NombreNegocio;
            solicitud.AntiguedadNegocioMeses = request.AntiguedadNegocioMeses;
            solicitud.DireccionNegocio = request.DireccionNegocio;
            solicitud.TelefonoNegocio = request.TelefonoNegocio;
            solicitud.LatitudNegocio = request.LatitudNegocio;
            solicitud.LongitudNegocio = request.LongitudNegocio;
            solicitud.EsAsalariado = request.EsAsalariado;
            solicitud.Empleador = request.Empleador;
            solicitud.Puesto = request.Puesto;
            solicitud.AntiguedadEmpleoMeses = request.AntiguedadEmpleoMeses;
            solicitud.SalarioMensual = request.SalarioMensual;
            solicitud.TelefonoEmpleo = request.TelefonoEmpleo;
            solicitud.DiaCobro = request.DiaCobro;
            solicitud.MontoSolicitado = request.MontoSolicitado;
            solicitud.TipoCuotaId = request.TipoCuotaId;
            solicitud.Plazo = request.Plazo;
            solicitud.TasaInteres = request.TasaInteres;
            solicitud.TipoTasa = request.TipoTasa;
            solicitud.MetodoInteres = request.MetodoInteres;
            solicitud.FrecuenciaPago = request.FrecuenciaPago;
            solicitud.FechaInicioEstimada = request.FechaInicioEstimada;
            solicitud.DiasExcluidosJson = request.DiasExcluidosJson;
            solicitud.DiasEspecificosJson = request.DiasEspecificosJson;
            solicitud.MonedaId = request.MonedaId;
            solicitud.TipoPrestamoId = request.TipoPrestamoId;
            solicitud.GestorId = request.GestorId ?? solicitud.GestorId ?? user?.UserId.ToString();
            solicitud.FirmaBase64 = request.FirmaBase64;
            solicitud.BienesGarantiaJson = request.BienesGarantia.Count > 0 ? JsonSerializer.Serialize(request.BienesGarantia) : null;
            solicitud.DocumentosJson = request.Documentos.Count > 0 ? JsonSerializer.Serialize(request.Documentos) : null;

            // Vuelve a estar pendiente: el item de cola existente se reactiva (o se crea).
            solicitud.Estado = "Pendiente";
            solicitud.IsSynced = false;
            solicitud.ErrorSync = null;
            solicitud.UpdatedAt = DateTime.UtcNow;

            var enCola = await db.SyncQueue.FirstOrDefaultAsync(q => q.EntityType == "SolicitudCredito" && q.EntityId == id);
            if (enCola is not null)
            {
                enCola.LastAttemptAt = null;
                enCola.ErrorMessage = null;
            }
            else
            {
                db.SyncQueue.Add(new SyncQueueItem
                {
                    Id = Guid.NewGuid(),
                    EntityType = "SolicitudCredito",
                    EntityId = id,
                    Operation = "Create",
                    PayloadJson = string.Empty,
                    Priority = 2,
                });
            }

            await db.SaveChangesAsync();
            return true;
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
                FechaGestion = DateTime.UtcNow,
                Resultado = "Registrada",
                Notas = notas,
                PersonaContacto = request.NombreSolicitante ?? request.NumeroDocumento,
                FirmaBase64 = request.FirmaBase64,
                Latitud = request.Latitud,
                Longitud = request.Longitud,
                Monto = request.MontoSolicitado,
            });
        }

        public async Task<List<SolicitudCreditoLocalResumenDto>> ObtenerLocalesAsync()
        {
            var user = await _auth.GetCurrentUserAsync();
            var gestorId = user?.UserId.ToString() ?? string.Empty;

            await using var db = await _dbFactory.CreateDbContextAsync();
            var items = await db.SolicitudesCreditoLocal
                .AsNoTracking()
                .Where(s => s.GestorId == gestorId)
                .OrderByDescending(s => s.UpdatedAt)
                .ToListAsync();

            return items.Select(MapToResumenDto).ToList();
        }

        public async Task<SolicitudCreditoLocalDetalleDto?> ObtenerLocalPorIdAsync(Guid id)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var item = await db.SolicitudesCreditoLocal
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            return item is null ? null : MapToDetalleDto(item);
        }

        private static SolicitudCreditoLocalResumenDto MapToResumenDto(SolicitudCreditoLocal s)
        {
            return new SolicitudCreditoLocalResumenDto
            {
                Id = s.Id,
                ServerSolicitudId = s.ServerSolicitudId,
                CodigoSolicitud = s.CodigoSolicitud,
                ClienteNombre = s.NombreSolicitante,
                ClienteDocumento = s.NumeroDocumento,
                MontoSolicitado = s.MontoSolicitado,
                MonedaCodigo = s.MonedaCodigo ?? string.Empty,
                MonedaSimbolo = s.MonedaSimbolo ?? "C$",
                Plazo = s.Plazo,
                Estado = s.Estado,
                IsSynced = s.IsSynced,
                ErrorSync = s.ErrorSync,
                CreatedAt = s.UpdatedAt,
            };
        }

        private static SolicitudCreditoLocalDetalleDto MapToDetalleDto(SolicitudCreditoLocal s)
        {
            var dto = new SolicitudCreditoLocalDetalleDto
            {
                Id = s.Id,
                CodigoSolicitud = s.CodigoSolicitud ?? string.Empty,
                TipoOperacion = s.TipoOperacion,
                ClienteId = s.ClienteId,
                ClienteNombre = s.NombreSolicitante,
                ClienteDocumento = s.NumeroDocumento,
                PrestamoId = s.PrestamoId,
                NombreSolicitante = s.NombreSolicitante,
                TipoDocumentoId = s.TipoDocumentoId,
                NumeroDocumento = s.NumeroDocumento,
                Direccion = s.Direccion,
                Telefono = s.Telefono,
                Email = s.Email,
                EstadoCivil = s.EstadoCivil,
                TiempoResidencia = s.TiempoResidencia,
                Latitud = s.Latitud,
                Longitud = s.Longitud,
                NombreConyugue = s.NombreConyugue,
                TelefonoConyugue = s.TelefonoConyugue,
                TieneNegocio = s.TieneNegocio,
                NombreNegocio = s.NombreNegocio,
                AntiguedadNegocioMeses = s.AntiguedadNegocioMeses,
                DireccionNegocio = s.DireccionNegocio,
                TelefonoNegocio = s.TelefonoNegocio,
                LatitudNegocio = s.LatitudNegocio,
                LongitudNegocio = s.LongitudNegocio,
                EsAsalariado = s.EsAsalariado,
                Empleador = s.Empleador,
                Puesto = s.Puesto,
                AntiguedadEmpleoMeses = s.AntiguedadEmpleoMeses,
                SalarioMensual = s.SalarioMensual,
                TelefonoEmpleo = s.TelefonoEmpleo,
                DiaCobro = s.DiaCobro,
                MontoSolicitado = s.MontoSolicitado,
                TipoCuotaId = s.TipoCuotaId,
                Plazo = s.Plazo,
                TasaInteres = s.TasaInteres,
                TipoTasa = s.TipoTasa,
                MetodoInteres = s.MetodoInteres,
                FrecuenciaPago = s.FrecuenciaPago,
                DiasExcluidosJson = s.DiasExcluidosJson,
                DiasEspecificosJson = s.DiasEspecificosJson,
                MonedaId = s.MonedaId,
                MonedaCodigo = s.MonedaCodigo ?? string.Empty,
                MonedaSimbolo = s.MonedaSimbolo ?? "C$",
                TipoPrestamoId = s.TipoPrestamoId,
                EstadoNombre = s.Estado,
                GestorId = s.GestorId,
                FirmaBase64 = s.FirmaBase64,
                EstadoLocal = s.Estado,
                IsSynced = s.IsSynced,
                ErrorSync = s.ErrorSync,
                CreatedAt = s.UpdatedAt,
            };

            try
            {
                if (!string.IsNullOrWhiteSpace(s.BienesGarantiaJson))
                    dto.BienesGarantia = JsonSerializer.Deserialize<List<BienGarantiaDto>>(s.BienesGarantiaJson) ?? new();
            }
            catch { }

            try
            {
                if (!string.IsNullOrWhiteSpace(s.DocumentosJson))
                    dto.Documentos = JsonSerializer.Deserialize<List<SolicitudDocumentoDto>>(s.DocumentosJson) ?? new();
            }
            catch { }

            return dto;
        }

        public async Task<string> ExportarLocalesAsync()
        {
            var user = await _auth.GetCurrentUserAsync();
            var gestorId = user?.UserId.ToString() ?? string.Empty;

            await using var db = await _dbFactory.CreateDbContextAsync();
            var solicitudes = await db.SolicitudesCreditoLocal
                .AsNoTracking()
                .Where(s => s.GestorId == gestorId)
                .OrderByDescending(s => s.UpdatedAt)
                .ToListAsync();

            if (solicitudes.Count == 0)
                return "No hay solicitudes locales para exportar.";

            var json = JsonSerializer.Serialize(solicitudes, new JsonSerializerOptions { WriteIndented = false });
            var backupDir = Path.Combine(FileSystem.AppDataDirectory, "backups");
            Directory.CreateDirectory(backupDir);
            var fileName = $"solicitudes_backup_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            var path = Path.Combine(backupDir, fileName);
            await File.WriteAllTextAsync(path, json);

            await Share.RequestAsync(new ShareFileRequest
            {
                Title = "Backup de solicitudes",
                File = new ShareFile(path),
            });

            return $"Backup de {solicitudes.Count} solicitudes generado. Compartilo por WhatsApp, correo o Drive para no perderlo.";
        }

        public async Task<int> ImportarLocalesAsync()
        {
            var customFileType = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.iOS, new[] { "public.json" } },
                { DevicePlatform.Android, new[] { "application/json" } },
                { DevicePlatform.WinUI, new[] { ".json" } },
                { DevicePlatform.MacCatalyst, new[] { "public.json" } },
            });

            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "Seleccionar backup de solicitudes",
                FileTypes = customFileType,
            });

            if (result is null)
                return 0;

            await using var stream = await result.OpenReadAsync();
            using var reader = new StreamReader(stream);
            var json = await reader.ReadToEndAsync();
            var solicitudes = JsonSerializer.Deserialize<List<SolicitudCreditoLocal>>(json);

            if (solicitudes is null || solicitudes.Count == 0)
                return 0;

            await using var db = await _dbFactory.CreateDbContextAsync();
            var existingIds = await db.SolicitudesCreditoLocal.Select(s => s.Id).ToListAsync();
            var nuevas = solicitudes.Where(s => !existingIds.Contains(s.Id)).ToList();

            foreach (var s in nuevas)
            {
                s.UpdatedAt = DateTime.UtcNow;
            }

            await db.SolicitudesCreditoLocal.AddRangeAsync(nuevas);

            foreach (var s in nuevas.Where(s => !s.IsSynced))
            {
                db.SyncQueue.Add(new SyncQueueItem
                {
                    Id = Guid.NewGuid(),
                    EntityType = "SolicitudCredito",
                    EntityId = s.Id,
                    Operation = "Create",
                    PayloadJson = string.Empty,
                    Priority = 2,
                    CreatedAt = DateTime.UtcNow,
                });
            }

            await db.SaveChangesAsync();
            return nuevas.Count;
        }
    }
}
