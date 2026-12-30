using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Domain.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;
using Microsoft.EntityFrameworkCore;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class SolicitudCreditoService : ISolicitudCreditoService
    {
        private readonly ISolicitudCreditoRepository _solicitudRepo;
        private readonly IClienteRepository _clienteRepo;
        private readonly IPrestamoRepository _prestamoRepo;
        private readonly IConsecutivoService _consecutivoService;
        private readonly IReglaNegocioService _reglaNegocioService;
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSupervisionAssignmentRepository _supervisorRepo;
        private readonly IGestorCobranzaRepository _gestorCobranzaRepo;
        private readonly IGestionCobranzaRepository _gestionCobranzaRepo;
        private readonly IGestionClienteRepository _gestionClienteRepo;
        private readonly IContratoTemplateRepository _contratoTemplateRepo;
        private readonly IZonaHorariaService _zonaHoraria;
        private readonly INotificacionService _notificacionService;
        private readonly IFileStorageService _fileStorage;
        private readonly IBaseRepository<ClienteDocumento> _clienteDocRepo;
        private readonly ISubscriptionLimitService _limitService;

        /// <summary>Tipos de documento que pertenecen a la persona, no a un tramite puntual.</summary>
        private static readonly string[] TiposDocumentosPersonales =
        {
            "CedulaFrontal",
            "CedulaPosterior",
            "Selfie",
        };

        public SolicitudCreditoService(
            ISolicitudCreditoRepository solicitudRepo,
            IClienteRepository clienteRepo,
            IPrestamoRepository prestamoRepo,
            IConsecutivoService consecutivoService,
            IReglaNegocioService reglaNegocioService,
            ICatalogoLookup catalogoLookup,
            IUnitOfWork unitOfWork,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser,
            IUserSupervisionAssignmentRepository supervisorRepo,
            IGestorCobranzaRepository gestorCobranzaRepo,
            IGestionCobranzaRepository gestionCobranzaRepo,
            IGestionClienteRepository gestionClienteRepo,
            IContratoTemplateRepository contratoTemplateRepo,
            IZonaHorariaService zonaHoraria,
            INotificacionService notificacionService,
            IFileStorageService fileStorage,
            IBaseRepository<ClienteDocumento> clienteDocRepo,
            ISubscriptionLimitService limitService)
        {
            _solicitudRepo = solicitudRepo;
            _clienteRepo = clienteRepo;
            _prestamoRepo = prestamoRepo;
            _consecutivoService = consecutivoService;
            _reglaNegocioService = reglaNegocioService;
            _catalogoLookup = catalogoLookup;
            _unitOfWork = unitOfWork;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
            _supervisorRepo = supervisorRepo;
            _gestorCobranzaRepo = gestorCobranzaRepo;
            _gestionCobranzaRepo = gestionCobranzaRepo;
            _gestionClienteRepo = gestionClienteRepo;
            _contratoTemplateRepo = contratoTemplateRepo;
            _zonaHoraria = zonaHoraria;
            _notificacionService = notificacionService;
            _fileStorage = fileStorage;
            _clienteDocRepo = clienteDocRepo;
            _limitService = limitService;
        }

        public async Task<List<SolicitudCreditoDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var ids = await _supervisorRepo.GetAllSubordinateAuthUserIdsRecursiveAsync(_currentUser.UserId, cancellationToken);
            var items = _currentUser.Permissions.Contains("Solicitudes.ReadAll")
                ? await _solicitudRepo.GetAllWithDetailsAsync(cancellationToken)
                : await _solicitudRepo.GetAllWithDetailsAsync(s => s.GestorId == _currentUser.UserId || (s.GestorId != null && ids.Contains(s.GestorId)), cancellationToken);
            return items.Select(MapToDto).ToList();
        }

        public async Task<List<SolicitudCreditoDto>> GetMisSolicitudesAsync(string gestorId, CancellationToken cancellationToken = default)
        {
            var items = await _solicitudRepo.GetAllWithDetailsAsync(s => s.GestorId == gestorId, cancellationToken);
            return items.Select(MapToDto).OrderByDescending(s => s.CreatedAt).ToList();
        }

        public async Task<SolicitudCreditoDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var item = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            return item is null ? null : MapToDto(item);
        }

        public async Task<SolicitudCreditoDto> CreateAsync(CreateSolicitudCreditoRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no disponible");
            var tipoOperacion = request.TipoOperacion ?? SolicitudCreditoTipoOperacion.Nuevo;

            await ValidarDatosCreacionAsync(request, tipoOperacion, cancellationToken);

            // El método de interés y el tipo de tasa los definen los parámetros de la
            // empresa (modelo informal = Flat fijo + tasa flat), no lo que traiga el
            // cliente; así ninguna versión vieja de la APK o de la web los salta.
            var clasificacionCreacionId = await ObtenerClasificacionClienteIdAsync(request.ClienteId, request.PrestamoId, cancellationToken);
            (request.MetodoInteres, request.TipoTasa) = await ResolverParametrosCalculoAsync(request.TasaInteres, clasificacionCreacionId, cancellationToken);

            // Fotos de cedula ya registradas del cliente: una renovacion las reutiliza
            // en lugar de pedirle al gestor que las tome otra vez.
            var cedulasRegistradas = await ObtenerCedulasRegistradasAsync(request.ClienteId, cancellationToken);

            await ValidarDocumentosRequeridosAsync(request.Documentos?.Select(d => d.Tipo), cedulasRegistradas, cancellationToken);
            ValidarDocumentos(request.Documentos);

            var estadoBorrador = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("Borrador", cancellationToken);
            var codigo = await _consecutivoService.GenerarSiguienteParaEntidadAsync("SolicitudCredito", cancellationToken);

            var solicitud = new SolicitudCredito
            {
                TenantId = tenantId,
                CodigoSolicitud = codigo,
                TipoOperacion = tipoOperacion,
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
                UbicacionNegocio = GeoExtensions.ToPoint(request.LatitudNegocio, request.LongitudNegocio),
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
                DiasExcluidosJson = request.DiasExcluidosJson,
                DiasEspecificosJson = request.DiasEspecificosJson,
                MonedaId = request.MonedaId,
                TipoPrestamoId = request.TipoPrestamoId,
                EstadoId = estadoBorrador.Id,
                GestorId = request.GestorId ?? _currentUser.UserId,
                FechaInicioEstimada = request.FechaInicioEstimada?.ToUniversalTime(),
                FirmaBase64 = string.Empty,
                CreatedBy = userId,
                BienesGarantia = request.BienesGarantia.Select(b => new BienGarantia
                {
                    Item = b.Item,
                    UbicacionGarantia = b.UbicacionGarantia,
                    Descripcion = b.Descripcion,
                    MarcaModelo = b.MarcaModelo,
                    ValorEstimado = b.ValorEstimado,
                    Condicion = b.Condicion,
                    CreatedBy = userId,
                }).ToList(),
                Documentos = request.Documentos?.Select(d => new SolicitudDocumento
                {
                    TenantId = tenantId,
                    Tipo = d.Tipo,
                    NombreArchivo = d.NombreArchivo,
                    ContentType = d.ContentType,
                    Base64Contenido = string.Empty,
                    TamanioBytes = 0,
                    ObjectKey = null,
                    PublicUrl = null,
                    CreatedBy = userId,
                }).ToList() ?? new List<SolicitudDocumento>(),
            };

            // Subir firma a Garage si viene en el request
            if (!string.IsNullOrWhiteSpace(request.FirmaBase64))
            {
                var firmaResult = await _fileStorage.UploadAsync(
                    "solicitudes_credito",
                    codigo, // usamos el código como ID temporal hasta tener el ID real
                    "firma.png",
                    request.FirmaBase64,
                    "image/png",
                    cancellationToken);
                solicitud.FirmaBase64 = string.Empty;
                solicitud.FirmaObjectKey = firmaResult.ObjectKey;
                solicitud.FirmaUrl = firmaResult.PublicUrl;
            }

            // Subir documentos a Garage
            if (request.Documentos is not null)
            {
                solicitud.Documentos = new List<SolicitudDocumento>();
                foreach (var d in request.Documentos)
                {
                    var docResult = await _fileStorage.UploadAsync(
                        "solicitudes_documentos",
                        codigo,
                        d.NombreArchivo,
                        d.Base64Contenido,
                        d.ContentType,
                        cancellationToken);

                    solicitud.Documentos.Add(new SolicitudDocumento
                    {
                        TenantId = tenantId,
                        Tipo = d.Tipo,
                        NombreArchivo = d.NombreArchivo,
                        ContentType = d.ContentType,
                        Base64Contenido = string.Empty,
                        TamanioBytes = CalcularTamanioBase64(d.Base64Contenido),
                        ObjectKey = docResult.ObjectKey,
                        PublicUrl = docResult.PublicUrl,
                        CreatedBy = userId,
                    });
                }
            }

            // Renovacion: presentar en la solicitud la cedula que el cliente ya tiene
            // registrada (misma foto de Garage, sin volver a pedirla al gestor).
            foreach (var registrada in cedulasRegistradas)
            {
                if (solicitud.Documentos.Any(d => string.Equals(d.Tipo, registrada.Tipo, StringComparison.OrdinalIgnoreCase)))
                    continue;

                solicitud.Documentos.Add(new SolicitudDocumento
                {
                    TenantId = tenantId,
                    Tipo = registrada.Tipo,
                    NombreArchivo = registrada.NombreArchivo,
                    ContentType = registrada.ContentType,
                    Base64Contenido = string.Empty,
                    TamanioBytes = registrada.TamanioBytes,
                    ObjectKey = registrada.ObjectKey,
                    PublicUrl = registrada.PublicUrl,
                    CreatedBy = userId,
                });
            }

            await _solicitudRepo.AddAsync(solicitud, cancellationToken);

            string? advertencia = null;
            if (await VincularClienteExistentePorDocumentoAsync(solicitud, cancellationToken))
            {
                advertencia = $"Se vinculó la solicitud al cliente existente con documento {solicitud.NumeroDocumento}.";
            }

            // Los documentos personales (cedula, selfie) quedan asociados al cliente:
            // son de la persona y deben seguir disponibles aunque esta solicitud o el
            // prestamo que la originaron cambien o desaparezcan.
            if (solicitud.ClienteId.HasValue)
                await VincularDocumentosPersonalesAsync(solicitud, solicitud.ClienteId.Value, userId, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var dto = MapToDto(solicitud);
            dto.MensajeAdvertencia = advertencia;
            return dto;
        }

        public async Task<SolicitudCreditoDto?> UpdateAsync(Guid id, UpdateSolicitudCreditoRequest request, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return null;

            if (solicitud.Estado.Nombre != "Borrador" && solicitud.Estado.Nombre != "EnRevisión")
                throw new InvalidOperationException("Solo se puede editar solicitudes en estado Borrador o EnRevisión");

            return await ApplyUpdateAsync(solicitud, request, cancellationToken);
        }

        public async Task<SolicitudCreditoDto?> UpdateOwnAsync(Guid id, UpdateSolicitudCreditoRequest request, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return null;

            if (solicitud.GestorId != _currentUser.UserId)
                throw new InvalidOperationException("No puede editar solicitudes de otro gestor");

            if (solicitud.Estado.Nombre != "Borrador" && solicitud.Estado.Nombre != "EnRevisión")
                throw new InvalidOperationException("Solo se puede editar solicitudes en estado Borrador o EnRevisión");

            return await ApplyUpdateAsync(solicitud, request, cancellationToken);
        }

        private async Task<SolicitudCreditoDto?> ApplyUpdateAsync(SolicitudCredito solicitud, UpdateSolicitudCreditoRequest request, CancellationToken cancellationToken)
        {
            if (solicitud is null) return null;

            if (solicitud.Estado.Nombre != "Borrador" && solicitud.Estado.Nombre != "EnRevisión")
                throw new InvalidOperationException("Solo se puede editar solicitudes en estado Borrador o EnRevisión");

            var tipoOperacion = request.TipoOperacion ?? solicitud.TipoOperacion;
            await ValidarDatosActualizacionAsync(request, solicitud, tipoOperacion, cancellationToken);

            // Igual que al crear: los parámetros de cálculo mandan aunque la edición no
            // los traiga, y la tasa se valida contra la lista disponible.
            var clasificacionEdicionId = await ObtenerClasificacionClienteIdAsync(
                request.ClienteId ?? solicitud.ClienteId, request.PrestamoId ?? solicitud.PrestamoId, cancellationToken);
            (request.MetodoInteres, request.TipoTasa) = await ResolverParametrosCalculoAsync(
                request.TasaInteres ?? solicitud.TasaInteres, clasificacionEdicionId, cancellationToken);
            await ValidarDocumentosRequeridosAsync(request.Documentos?.Select(d => d.Tipo), request.ClienteId ?? solicitud.ClienteId, cancellationToken);
            ValidarDocumentos(request.Documentos);

            if (request.TipoOperacion is not null) solicitud.TipoOperacion = request.TipoOperacion;
            if (request.ClienteId.HasValue) solicitud.ClienteId = request.ClienteId.Value;
            if (request.PrestamoId.HasValue) solicitud.PrestamoId = request.PrestamoId.Value;
            if (request.NombreSolicitante is not null) solicitud.NombreSolicitante = request.NombreSolicitante;
            if (request.TipoDocumentoId.HasValue) solicitud.TipoDocumentoId = request.TipoDocumentoId.Value;
            if (request.NumeroDocumento is not null) solicitud.NumeroDocumento = request.NumeroDocumento;
            if (request.Direccion is not null) solicitud.Direccion = request.Direccion;
            if (request.Telefono is not null) solicitud.Telefono = request.Telefono;
            if (request.Email is not null) solicitud.Email = request.Email;
            if (request.EstadoCivil is not null) solicitud.EstadoCivil = request.EstadoCivil;
            if (request.TiempoResidencia is not null) solicitud.TiempoResidencia = request.TiempoResidencia;
            if (request.Latitud.HasValue || request.Longitud.HasValue)
            {
                solicitud.Latitud = request.Latitud;
                solicitud.Longitud = request.Longitud;
            }
            if (request.NombreConyugue is not null) solicitud.NombreConyugue = request.NombreConyugue;
            if (request.TelefonoConyugue is not null) solicitud.TelefonoConyugue = request.TelefonoConyugue;
            if (request.TieneNegocio.HasValue) solicitud.TieneNegocio = request.TieneNegocio.Value;
            if (request.NombreNegocio is not null) solicitud.NombreNegocio = request.NombreNegocio;
            if (request.AntiguedadNegocioMeses.HasValue) solicitud.AntiguedadNegocioMeses = request.AntiguedadNegocioMeses.Value;
            if (request.DireccionNegocio is not null) solicitud.DireccionNegocio = request.DireccionNegocio;
            if (request.TelefonoNegocio is not null) solicitud.TelefonoNegocio = request.TelefonoNegocio;
            if (request.LatitudNegocio.HasValue || request.LongitudNegocio.HasValue)
                solicitud.UbicacionNegocio = GeoExtensions.ToPoint(request.LatitudNegocio, request.LongitudNegocio);
            if (request.EsAsalariado.HasValue) solicitud.EsAsalariado = request.EsAsalariado.Value;
            if (request.Empleador is not null) solicitud.Empleador = request.Empleador;
            if (request.Puesto is not null) solicitud.Puesto = request.Puesto;
            if (request.AntiguedadEmpleoMeses.HasValue) solicitud.AntiguedadEmpleoMeses = request.AntiguedadEmpleoMeses.Value;
            if (request.SalarioMensual.HasValue) solicitud.SalarioMensual = request.SalarioMensual.Value;
            if (request.TelefonoEmpleo is not null) solicitud.TelefonoEmpleo = request.TelefonoEmpleo;
            if (request.DiaCobro.HasValue) solicitud.DiaCobro = request.DiaCobro.Value;
            if (request.MontoSolicitado.HasValue) solicitud.MontoSolicitado = request.MontoSolicitado.Value;
            if (request.TipoCuotaId.HasValue) solicitud.TipoCuotaId = request.TipoCuotaId.Value;
            if (request.Plazo.HasValue) solicitud.Plazo = request.Plazo.Value;
            if (request.TasaInteres.HasValue) solicitud.TasaInteres = request.TasaInteres.Value;
            if (request.TipoTasa.HasValue) solicitud.TipoTasa = request.TipoTasa.Value;
            if (request.MetodoInteres.HasValue) solicitud.MetodoInteres = request.MetodoInteres.Value;
            if (request.FechaInicioEstimada.HasValue) solicitud.FechaInicioEstimada = request.FechaInicioEstimada.Value.ToUniversalTime();
            if (request.FrecuenciaPago.HasValue) solicitud.FrecuenciaPago = request.FrecuenciaPago.Value;
            if (request.DiasExcluidosJson is not null) solicitud.DiasExcluidosJson = request.DiasExcluidosJson;
            if (request.DiasEspecificosJson is not null) solicitud.DiasEspecificosJson = request.DiasEspecificosJson;
            if (request.MonedaId.HasValue) solicitud.MonedaId = request.MonedaId.Value;
            if (request.TipoPrestamoId.HasValue) solicitud.TipoPrestamoId = request.TipoPrestamoId.Value;
            if (request.GestorId is not null) solicitud.GestorId = request.GestorId;

            // Manejar firma
            if (request.FirmaBase64 is not null)
            {
                if (!string.IsNullOrWhiteSpace(request.FirmaBase64))
                {
                    var firmaResult = await _fileStorage.UploadAsync(
                        "solicitudes_credito",
                        solicitud.Id.ToString(),
                        "firma.png",
                        request.FirmaBase64,
                        "image/png",
                        cancellationToken);
                    solicitud.FirmaBase64 = string.Empty;
                    solicitud.FirmaObjectKey = firmaResult.ObjectKey;
                    solicitud.FirmaUrl = firmaResult.PublicUrl;
                }
                else
                {
                    // Si viene vacío, borrar la firma anterior de Garage
                    if (!string.IsNullOrWhiteSpace(solicitud.FirmaObjectKey))
                    {
                        await _fileStorage.DeleteAsync(solicitud.FirmaObjectKey, cancellationToken);
                    }
                    solicitud.FirmaBase64 = string.Empty;
                    solicitud.FirmaObjectKey = null;
                    solicitud.FirmaUrl = null;
                }
            }

            if (request.BienesGarantia is not null)
            {
                _unitOfWork.RemoveRange(solicitud.BienesGarantia);

                var nuevos = new List<BienGarantia>();
                var item = 1;
                foreach (var b in request.BienesGarantia)
                {
                    nuevos.Add(new BienGarantia
                    {
                        SolicitudCreditoId = solicitud.Id,
                        Item = item++,
                        UbicacionGarantia = b.UbicacionGarantia,
                        Descripcion = b.Descripcion,
                        MarcaModelo = b.MarcaModelo,
                        ValorEstimado = b.ValorEstimado,
                        Condicion = b.Condicion,
                        CreatedBy = _currentUser.UserId ?? "system",
                    });
                }
                await _unitOfWork.AddRangeAsync(nuevos, cancellationToken);
            }

            if (request.Documentos is not null)
            {
                // Borrar documentos antiguos de Garage
                foreach (var doc in solicitud.Documentos)
                {
                    if (!string.IsNullOrWhiteSpace(doc.ObjectKey))
                    {
                        await _fileStorage.DeleteAsync(doc.ObjectKey, cancellationToken);
                    }
                }
                _unitOfWork.RemoveRange(solicitud.Documentos);

                var nuevosDocs = new List<SolicitudDocumento>();
                foreach (var d in request.Documentos)
                {
                    var docResult = await _fileStorage.UploadAsync(
                        "solicitudes_documentos",
                        solicitud.Id.ToString(),
                        d.NombreArchivo,
                        d.Base64Contenido,
                        d.ContentType,
                        cancellationToken);

                    nuevosDocs.Add(new SolicitudDocumento
                    {
                        SolicitudCreditoId = solicitud.Id,
                        TenantId = solicitud.TenantId,
                        Tipo = d.Tipo,
                        NombreArchivo = d.NombreArchivo,
                        ContentType = d.ContentType,
                        Base64Contenido = string.Empty,
                        TamanioBytes = CalcularTamanioBase64(d.Base64Contenido),
                        ObjectKey = docResult.ObjectKey,
                        PublicUrl = docResult.PublicUrl,
                        CreatedBy = _currentUser.UserId ?? "system",
                    });
                }
                await _unitOfWork.AddRangeAsync(nuevosDocs, cancellationToken);
            }

            solicitud.UpdatedAt = DateTime.UtcNow;

            string? advertencia = null;
            if (await VincularClienteExistentePorDocumentoAsync(solicitud, cancellationToken))
            {
                advertencia = $"Se vinculó la solicitud al cliente existente con documento {solicitud.NumeroDocumento}.";
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var dto = MapToDto(solicitud);
            dto.MensajeAdvertencia = advertencia;
            return dto;
        }

        public async Task<SolicitudCreditoDto?> SubmitAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return null;

            if (solicitud.Estado.Nombre != "Borrador")
                throw new InvalidOperationException("Solo se puede enviar a revisión solicitudes en estado Borrador");

            return await ApplySubmitAsync(solicitud, cancellationToken);
        }

        public async Task<SolicitudCreditoDto?> SubmitOwnAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return null;

            if (solicitud.GestorId != _currentUser.UserId)
                throw new InvalidOperationException("No puede enviar a revisión solicitudes de otro gestor");

            if (solicitud.Estado.Nombre != "Borrador")
                throw new InvalidOperationException("Solo se puede enviar a revisión solicitudes en estado Borrador");

            return await ApplySubmitAsync(solicitud, cancellationToken);
        }

        private async Task<SolicitudCreditoDto?> ApplySubmitAsync(SolicitudCredito solicitud, CancellationToken cancellationToken)
        {
            await ValidarDocumentosRequeridosAsync(solicitud.Documentos.Select(d => d.Tipo), solicitud.ClienteId, cancellationToken);

            string? advertencia = null;
            if (await VincularClienteExistentePorDocumentoAsync(solicitud, cancellationToken))
            {
                advertencia = $"Se vinculó la solicitud al cliente existente con documento {solicitud.NumeroDocumento}.";
            }

            var estadoRevision = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("EnRevisión", cancellationToken);
            solicitud.EstadoId = estadoRevision.Id;
            solicitud.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var dto = MapToDto(solicitud);
            dto.MensajeAdvertencia = advertencia;
            return dto;
        }

        public async Task<PrestamoResultDto?> ApproveAsync(Guid id, AprobarSolicitudCreditoRequest request, string userId, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return null;

            if (solicitud.Estado.Nombre != "EnRevisión")
                throw new InvalidOperationException("Solo se puede aprobar solicitudes en estado EnRevisión");

            var tipoPrestamo = await _catalogoLookup.GetByIdAsync<TipoPrestamo>(solicitud.TipoPrestamoId, cancellationToken)
                ?? throw new InvalidOperationException("Tipo de préstamo de la solicitud no encontrado");

            if (request.PlazoAprobado > tipoPrestamo.PlazoMaximoMeses)
                throw new InvalidOperationException($"El plazo aprobado no puede exceder {tipoPrestamo.PlazoMaximoMeses} meses para '{tipoPrestamo.Nombre}'");

            if (request.MontoAprobado > solicitud.MontoSolicitado)
                throw new InvalidOperationException("El monto aprobado no puede exceder el monto solicitado");

            // Límite del plan: créditos activos del tenant (ausente = sin límite). Las
            // renovaciones liberan cupo porque el préstamo anterior pasa a Refinanciado.
            var maxPrestamos = await _limitService.GetLimitAsync("Prestamos.LoanManagement");
            if (maxPrestamos.HasValue)
            {
                var prestamosActivos = await _prestamoRepo.GetAllAsync(
                    p => p.Estado.Nombre == "Activo" || p.Estado.Nombre == "Mora",
                    cancellationToken);
                if (prestamosActivos.Count >= maxPrestamos.Value)
                    throw new InvalidOperationException($"El plan actual permite hasta {maxPrestamos.Value} préstamos activos. Actualiza el plan para aprobar más créditos.");
            }

            using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                Cliente cliente;
                bool clienteVinculadoExistente = false;
                Prestamo? prestamoAnterior = null;

                if (solicitud.TipoOperacion == SolicitudCreditoTipoOperacion.Renovacion)
                {
                    prestamoAnterior = await ValidarYPrepararRenovacionAsync(solicitud, request, cancellationToken);
                    cliente = prestamoAnterior.Cliente;
                }
                else
                {
                    var resolucion = await ObtenerOCrearClienteAsync(solicitud, userId, cancellationToken);
                    cliente = resolucion.Cliente;
                    clienteVinculadoExistente = resolucion.VinculadoExistente;

                    await ValidarSinPrestamoActivoAsync(cliente.Id, cancellationToken);
                }

                // Los documentos personales de la solicitud (cedula, selfie) quedan
                // asociados al cliente definitivo: aqui se resuelve o se crea, y la
                // relacion no debe depender de la solicitud ni del prestamo.
                await VincularDocumentosPersonalesAsync(solicitud, cliente.Id, userId, cancellationToken);

                var estadoAprobado = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("Aprobado", cancellationToken);
                var estadoActivo = await _catalogoLookup.GetByNameAsync<EstadoPrestamo>("Activo", cancellationToken);
                var estadoPendiente = await _catalogoLookup.GetByNameAsync<EstadoCuota>("Pendiente", cancellationToken);
                var estadoRefinanciado = await _catalogoLookup.GetByNameAsync<EstadoPrestamo>("Refinanciado", cancellationToken);

                var tipoCuotaAprobado = await _catalogoLookup.GetByIdAsync<TipoCuota>(request.TipoCuotaAprobadoId, cancellationToken)
                    ?? throw new InvalidOperationException("Tipo de cuota aprobado no encontrado");

                var fechaDesembolsoUtc = request.FechaDesembolso.ToUniversalTime();
                var fechaVencimiento = CalcularFechaVencimiento(fechaDesembolsoUtc, request.PlazoAprobado, tipoCuotaAprobado.DiasPeriodo);
                var codigoPrestamo = await _consecutivoService.GenerarSiguienteParaEntidadAsync("Prestamo", cancellationToken);

                var prestamo = new Prestamo
                {
                    TenantId = solicitud.TenantId,
                    Codigo = codigoPrestamo,
                    SolicitudCreditoId = solicitud.Id,
                    ClienteId = cliente.Id,
                    TipoPrestamoId = solicitud.TipoPrestamoId,
                    TipoCuotaId = request.TipoCuotaAprobadoId,
                    GestorId = solicitud.GestorId,
                    MontoAprobado = request.MontoAprobado,
                    TasaInteres = request.TasaInteresAprobada,
                    PlazoMeses = request.PlazoAprobado,
                    FechaDesembolso = fechaDesembolsoUtc,
                    FechaVencimiento = fechaVencimiento,
                    SaldoPendiente = request.MontoAprobado,
                    SaldoCapital = request.MontoAprobado,
                    MonedaId = solicitud.MonedaId,
                    EstadoId = estadoActivo.Id,
                    PrestamoAnteriorId = prestamoAnterior?.Id,
                    DiasExcluidosJson = solicitud.DiasExcluidosJson,
                    CreatedBy = userId,
                };

                await _prestamoRepo.AddAsync(prestamo, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var planPagos = AmortizacionHelper.CalcularAmortizacion(
                    _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible"),
                    prestamo.Id,
                    request.MontoAprobado,
                    request.TasaInteresAprobada,
                    request.PlazoAprobado,
                    tipoCuotaAprobado.DiasPeriodo,
                    tipoCuotaAprobado.PeriodosPorAnio,
                    fechaDesembolsoUtc,
                    estadoPendiente.Id,
                    metodoInteres: solicitud.MetodoInteres,
                    tipoTasa: solicitud.TipoTasa,
                    diasExcluidos: AmortizacionHelper.DeserializarDias(solicitud.DiasExcluidosJson),
                    diasEspecificos: AmortizacionHelper.DeserializarDias(solicitud.DiasEspecificosJson));

                foreach (var plan in planPagos)
                    plan.Prestamo = prestamo;

                await _unitOfWork.AddRangeAsync(planPagos, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                prestamo.SaldoCapital = planPagos.Sum(c => c.Capital);
                prestamo.SaldoPendiente = planPagos.Sum(c => c.MontoCuota);
                prestamo.FechaVencimiento = planPagos.LastOrDefault()?.FechaVencimiento ?? fechaVencimiento;
                prestamo.UpdatedAt = DateTime.UtcNow;

                if (prestamoAnterior is not null)
                {
                    prestamoAnterior.EstadoId = estadoRefinanciado.Id;
                    prestamoAnterior.UpdatedAt = DateTime.UtcNow;
                }

                var numeroContrato = !string.IsNullOrEmpty(request.NumeroContrato)
                    ? request.NumeroContrato
                    : await _consecutivoService.GenerarSiguienteParaEntidadAsync("Contrato", cancellationToken);

                var tasaMoratoria = await _reglaNegocioService.ObtenerValorAsync(cliente.ClasificacionId, "Prestamo", "TasaMoraDefault", 2.0m, cancellationToken);
                var contratoHtml = await GenerarContratoHtmlAsync(solicitud, cliente, prestamo, planPagos, prestamoAnterior, numeroContrato, tasaMoratoria, cancellationToken);

                var contrato = new Contrato
                {
                    TenantId = solicitud.TenantId,
                    PrestamoId = prestamo.Id,
                    NumeroContrato = numeroContrato,
                    FechaFirma = DateTime.UtcNow,
                    ContenidoHtml = contratoHtml,
                    CreatedBy = userId,
                };

                prestamo.Contrato = contrato;
                await _unitOfWork.AddRangeAsync(new[] { contrato }, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                var estadoGestion = await _catalogoLookup.GetByNameAsync<EstadoGestionCobranza>("PendienteDesembolso", cancellationToken);
                var gestorCobranza = !string.IsNullOrEmpty(solicitud.GestorId)
                    ? (await _gestorCobranzaRepo.GetAllAsync(g => g.AuthUserId == solicitud.GestorId, cancellationToken)).FirstOrDefault()
                    : null;

                var gestion = new GestionCobranza
                {
                    TenantId = solicitud.TenantId,
                    PrestamoId = prestamo.Id,
                    GestorId = solicitud.GestorId ?? string.Empty,
                    GestorNombre = gestorCobranza?.NombreCompleto ?? solicitud.GestorId ?? "Sin gestor asignado",
                    GestorCobranzaId = gestorCobranza?.Id,
                    EstadoId = estadoGestion.Id,
                    FechaAsignacion = DateTime.UtcNow,
                    Notas = $"Creada automáticamente al aprobar solicitud {solicitud.CodigoSolicitud}",
                    CreatedBy = userId,
                };

                var tipoDesembolso = await _catalogoLookup.GetByNameAsync<TipoGestion>("Desembolso", cancellationToken);
                gestion.Registros.Add(new RegistroGestion
                {
                    TenantId = solicitud.TenantId,
                    TipoGestionId = tipoDesembolso.Id,
                    FechaGestion = prestamo.FechaDesembolso,
                    Resultado = "Pendiente",
                    Notas = "Desembolso pendiente de entrega",
                    CreatedBy = userId,
                });

                var estadoGestionClientePendiente = await _catalogoLookup.GetByNameAsync<EstadoGestionCliente>("Pendiente", cancellationToken);
                var gestionCliente = new GestionCliente
                {
                    TenantId = solicitud.TenantId,
                    ClienteId = cliente.Id,
                    PrestamoId = prestamo.Id,
                    TipoGestionId = tipoDesembolso.Id,
                    EstadoId = estadoGestionClientePendiente.Id,
                    GestorId = solicitud.GestorId ?? string.Empty,
                    GestorNombre = gestorCobranza?.NombreCompleto ?? solicitud.GestorId ?? "Sin gestor asignado",
                    FechaProgramada = prestamo.FechaDesembolso,
                    FechaAsignacion = DateTime.UtcNow,
                    Direccion = solicitud.Direccion,
                    Notas = "Entrega de desembolso",
                    Prioridad = 10,
                    CreatedBy = userId,
                };

                await _gestionClienteRepo.AddAsync(gestionCliente, cancellationToken);
                await _gestionCobranzaRepo.AddAsync(gestion, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                solicitud.EstadoId = estadoAprobado.Id;
                solicitud.MontoAprobado = request.MontoAprobado;
                solicitud.TipoCuotaAprobadoId = request.TipoCuotaAprobadoId;
                solicitud.PlazoAprobado = request.PlazoAprobado;
                solicitud.TasaInteresAprobada = request.TasaInteresAprobada;
                solicitud.FechaAprobacion = DateTime.UtcNow;
                solicitud.AprobadoPor = userId;
                solicitud.PrestamoId = prestamo.Id;
                solicitud.UpdatedAt = DateTime.UtcNow;

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitAsync(transaction, cancellationToken);

                if (!string.IsNullOrEmpty(solicitud.GestorId))
                {
                    var tenantId = _tenantContext.TenantId ?? Guid.Empty;
                    await _notificacionService.CrearAsync(
                        tenantId,
                        solicitud.GestorId,
                        "PrestamoAprobado",
                        $"Solicitud {solicitud.CodigoSolicitud} aprobada",
                        $"La solicitud {solicitud.CodigoSolicitud} fue aprobada. Se creó el préstamo {prestamo.Codigo}.",
                        prestamo.Id.ToString(),
                        cancellationToken);
                }

                prestamo = await _prestamoRepo.GetWithPlanPagosAsync(prestamo.Id, cancellationToken);
                var resultado = MapToPrestamoResult(prestamo!);
                if (clienteVinculadoExistente)
                {
                    resultado.MensajeAdvertencia = $"Se vinculó el préstamo al cliente existente con documento {cliente.NumeroDocumento}.";
                }
                return resultado;
            }
            catch
            {
                await _unitOfWork.RollbackAsync(transaction, cancellationToken);
                throw;
            }
        }

        public async Task<bool> RejectAsync(Guid id, string? motivo, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return false;

            if (solicitud.Estado.Nombre != "EnRevisión")
                throw new InvalidOperationException("Solo se puede rechazar solicitudes en estado EnRevisión");

            var estadoRechazado = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("Rechazado", cancellationToken);
            solicitud.EstadoId = estadoRechazado.Id;
            solicitud.MotivoRechazo = motivo;
            solicitud.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return false;

            if (solicitud.Estado.Nombre is "Aprobado" or "Cancelado")
                throw new InvalidOperationException("No se puede cancelar una solicitud aprobada o ya cancelada");

            var estadoCancelado = await _catalogoLookup.GetByNameAsync<EstadoSolicitud>("Cancelado", cancellationToken);
            solicitud.EstadoId = estadoCancelado.Id;
            solicitud.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<SolicitudCreditoDto?> AssignGestorAsync(Guid id, string gestorId, CancellationToken cancellationToken = default)
        {
            var solicitud = await _solicitudRepo.GetWithDetailsAsync(id, cancellationToken);
            if (solicitud is null) return null;

            solicitud.GestorId = gestorId;
            solicitud.UpdatedAt = DateTime.UtcNow;

            if (solicitud.PrestamoId.HasValue)
            {
                var prestamo = await _prestamoRepo.GetByIdAsync(solicitud.PrestamoId.Value, cancellationToken);
                if (prestamo is not null)
                {
                    prestamo.GestorId = gestorId;
                    prestamo.UpdatedAt = DateTime.UtcNow;

                    var gestiones = await _gestionCobranzaRepo.GetByPrestamoAsync(prestamo.Id, cancellationToken);
                    var gestion = gestiones.FirstOrDefault();
                    if (gestion is not null)
                    {
                        var gestor = await _gestorCobranzaRepo.GetAllAsync(g => g.AuthUserId == gestorId, cancellationToken);
                        var gestorCobranza = gestor.FirstOrDefault();
                        gestion.GestorId = gestorId;
                        gestion.GestorNombre = gestorCobranza?.NombreCompleto ?? gestorId;
                        gestion.GestorCobranzaId = gestorCobranza?.Id;
                        gestion.FechaAsignacion = DateTime.UtcNow;
                        gestion.UpdatedAt = DateTime.UtcNow;
                    }
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToDto(solicitud);
        }

        public async Task<SolicitudPendienteDto?> TieneSolicitudPendienteAsync(Guid clienteId, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId;
            var solicitudes = await _solicitudRepo.GetAllAsync(
                s => s.TenantId == tenantId
                    && s.ClienteId == clienteId
                    && (s.Estado.Nombre == "Borrador" || s.Estado.Nombre == "EnRevisión"),
                cancellationToken);

            var solicitud = solicitudes.OrderByDescending(s => s.CreatedAt).FirstOrDefault();
            if (solicitud is null) return null;

            return new SolicitudPendienteDto(solicitud.CodigoSolicitud, solicitud.Estado.Nombre, solicitud.CreatedAt);
        }

        #region Validaciones

        private async Task ValidarSinPrestamoActivoAsync(Guid clienteId, CancellationToken cancellationToken)
        {
            var prestamosActivos = await _prestamoRepo.GetAllAsync(
                p => p.ClienteId == clienteId
                    && (p.Estado.Nombre == "Activo" || p.Estado.Nombre == "Mora"),
                cancellationToken);

            var prestamo = prestamosActivos.FirstOrDefault();
            if (prestamo is not null)
                throw new InvalidOperationException(
                    $"El cliente ya tiene un préstamo activo ({prestamo.Codigo}). Solo puede acceder a un nuevo crédito cuando cancele su préstamo vigente o mediante una renovación.");
        }

        private async Task ValidarDatosCreacionAsync(CreateSolicitudCreditoRequest request, string tipoOperacion, CancellationToken cancellationToken)
        {
            if (request.EsAsalariado)
            {
                if (string.IsNullOrWhiteSpace(request.Empleador))
                    throw new InvalidOperationException("Si el cliente es asalariado, indique el empleador");
                if (string.IsNullOrWhiteSpace(request.Puesto))
                    throw new InvalidOperationException("Si el cliente es asalariado, indique el puesto");
                if (request.SalarioMensual is not > 0)
                    throw new InvalidOperationException("Si el cliente es asalariado, indique el salario mensual");
            }

            if (tipoOperacion == SolicitudCreditoTipoOperacion.Renovacion)
            {
                if (!request.ClienteId.HasValue || !request.PrestamoId.HasValue)
                    throw new InvalidOperationException("Renovación requiere cliente y préstamo anterior");

                var prestamo = await _prestamoRepo.GetWithPlanPagosAsync(request.PrestamoId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("Préstamo a renovar no encontrado");

                if (prestamo.ClienteId != request.ClienteId.Value)
                    throw new InvalidOperationException("El préstamo seleccionado no pertenece al cliente");

                if (prestamo.Estado?.Nombre is not "Activo" and not "Mora")
                    throw new InvalidOperationException("Solo se pueden renovar préstamos activos o en mora");
            }
            else if (!request.ClienteId.HasValue)
            {
                if (string.IsNullOrWhiteSpace(request.NombreSolicitante))
                    throw new InvalidOperationException("Nombre del solicitante es requerido");
                if (!request.TipoDocumentoId.HasValue)
                    throw new InvalidOperationException("Tipo de documento es requerido");
                if (string.IsNullOrWhiteSpace(request.NumeroDocumento))
                    throw new InvalidOperationException("Número de documento es requerido");
            }
            else
            {
                _ = await _clienteRepo.GetByIdAsync(request.ClienteId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("Cliente no encontrado");

                if (tipoOperacion != SolicitudCreditoTipoOperacion.Renovacion)
                    await ValidarSinPrestamoActivoAsync(request.ClienteId.Value, cancellationToken);
            }

            await ValidarCondicionesProductoAsync(
                request.TipoPrestamoId,
                request.MontoSolicitado,
                request.Plazo,
                request.TasaInteres,
                request.ClienteId,
                request.PrestamoId,
                cancellationToken);
        }

        private async Task ValidarDatosActualizacionAsync(UpdateSolicitudCreditoRequest request, SolicitudCredito solicitud, string tipoOperacion, CancellationToken cancellationToken)
        {
            if (tipoOperacion == SolicitudCreditoTipoOperacion.Renovacion)
            {
                var clienteId = request.ClienteId ?? solicitud.ClienteId;
                var prestamoId = request.PrestamoId ?? solicitud.PrestamoId;

                if (!clienteId.HasValue || !prestamoId.HasValue)
                    throw new InvalidOperationException("Renovación requiere cliente y préstamo anterior");

                var prestamo = await _prestamoRepo.GetWithPlanPagosAsync(prestamoId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("Préstamo a renovar no encontrado");

                if (prestamo.ClienteId != clienteId.Value)
                    throw new InvalidOperationException("El préstamo seleccionado no pertenece al cliente");

                if (prestamo.Estado?.Nombre is not "Activo" and not "Mora")
                    throw new InvalidOperationException("Solo se pueden renovar préstamos activos o en mora");
            }
            else if (request.ClienteId.HasValue || solicitud.ClienteId.HasValue)
            {
                var clienteId = request.ClienteId ?? solicitud.ClienteId;
                if (clienteId.HasValue)
                {
                    _ = await _clienteRepo.GetByIdAsync(clienteId.Value, cancellationToken)
                        ?? throw new InvalidOperationException("Cliente no encontrado");
                }
            }

            var tipoPrestamoId = request.TipoPrestamoId ?? solicitud.TipoPrestamoId;
            var monto = request.MontoSolicitado ?? solicitud.MontoSolicitado;
            var plazo = request.Plazo ?? solicitud.Plazo;
            var tasa = request.TasaInteres ?? solicitud.TasaInteres;
            var clienteSolicitudId = request.ClienteId ?? solicitud.ClienteId;
            var prestamoSolicitudId = request.PrestamoId ?? solicitud.PrestamoId;

            await ValidarCondicionesProductoAsync(
                tipoPrestamoId,
                monto,
                plazo,
                tasa,
                clienteSolicitudId,
                prestamoSolicitudId,
                cancellationToken);
        }

        private async Task ValidarCondicionesProductoAsync(
            Guid tipoPrestamoId,
            decimal montoSolicitado,
            int plazo,
            decimal tasaInteres,
            Guid? clienteId,
            Guid? prestamoId,
            CancellationToken cancellationToken)
        {
            var tipoPrestamo = await _catalogoLookup.GetByIdAsync<TipoPrestamo>(tipoPrestamoId, cancellationToken)
                ?? throw new InvalidOperationException("Tipo de préstamo no encontrado");

            if (plazo <= 0)
                throw new InvalidOperationException("El plazo debe ser mayor a cero");

            if (plazo > tipoPrestamo.PlazoMaximoMeses)
                throw new InvalidOperationException($"El plazo máximo para '{tipoPrestamo.Nombre}' es {tipoPrestamo.PlazoMaximoMeses} meses");

            if (tasaInteres <= 0)
                throw new InvalidOperationException("La tasa de interés debe ser mayor a cero");

            if (montoSolicitado <= 0)
                throw new InvalidOperationException("El monto solicitado debe ser mayor a cero");

            var clasificacionId = await ObtenerClasificacionClienteIdAsync(clienteId, prestamoId, cancellationToken);
            var montoMaximo = await _reglaNegocioService.ObtenerValorAsync(clasificacionId, "Solicitud", "MontoMaximo", 0m, cancellationToken);
            var montoMinimo = await _reglaNegocioService.ObtenerValorAsync(clasificacionId, "Solicitud", "MontoMinimo", 0m, cancellationToken);

            if (montoMinimo > 0 && montoSolicitado < montoMinimo)
                throw new InvalidOperationException($"El monto solicitado debe ser al menos {montoMinimo:C}");

            if (montoMaximo > 0 && montoSolicitado > montoMaximo)
                throw new InvalidOperationException($"El monto solicitado excede el límite permitido de {montoMaximo:C}");
        }

        /// <summary>
        /// Resuelve método de interés y tipo de tasa a partir de los parámetros de la empresa
        /// (o de la regla por clasificación del cliente si la tiene) y valida que la tasa
        /// enviada esté en la lista de tasas disponibles.
        /// </summary>
        private async Task<(int MetodoInteres, int TipoTasa)> ResolverParametrosCalculoAsync(
            decimal tasaInteres, Guid? clasificacionId, CancellationToken cancellationToken)
        {
            var modelo = await _reglaNegocioService.ObtenerValorAsync<string?>(clasificacionId, "Cartera", "ModeloAmortizacion", null, cancellationToken);
            var metodo = await _reglaNegocioService.ObtenerValorAsync<string?>(clasificacionId, "Cartera", "MetodoInteres", null, cancellationToken);
            var tipo = await _reglaNegocioService.ObtenerValorAsync<string?>(clasificacionId, "Cartera", "TipoTasa", null, cancellationToken);

            var tasasTexto = await _reglaNegocioService.ObtenerValorAsync<string?>(clasificacionId, "Solicitud", "TasasDisponibles", null, cancellationToken);
            var tasasDisponibles = ParametrosCalculo.LeerTasas(tasasTexto);
            if (!ParametrosCalculo.EsTasaDisponible(tasaInteres, tasasDisponibles))
                throw new InvalidOperationException($"La tasa {tasaInteres}% no está en la lista de tasas disponibles");

            return ParametrosCalculo.Resolver(modelo, metodo, tipo);
        }

        private async Task<Guid?> ObtenerClasificacionClienteIdAsync(Guid? clienteId, Guid? prestamoId, CancellationToken cancellationToken)
        {
            Guid? clienteObjetivoId = clienteId;

            if (!clienteObjetivoId.HasValue && prestamoId.HasValue)
            {
                var prestamo = await _prestamoRepo.GetByIdAsync(prestamoId.Value, cancellationToken);
                clienteObjetivoId = prestamo?.ClienteId;
            }

            if (!clienteObjetivoId.HasValue)
                return null;

            var cliente = await _clienteRepo.GetByIdAsync(clienteObjetivoId.Value, cancellationToken);
            return cliente?.ClasificacionId;
        }

        private async Task<Prestamo> ValidarYPrepararRenovacionAsync(SolicitudCredito solicitud, AprobarSolicitudCreditoRequest request, CancellationToken cancellationToken)
        {
            if (!solicitud.PrestamoId.HasValue)
                throw new InvalidOperationException("Solicitud de renovación sin préstamo asociado");

            var prestamoAnterior = await _prestamoRepo.GetWithPlanPagosAsync(solicitud.PrestamoId.Value, cancellationToken)
                ?? throw new InvalidOperationException("Préstamo anterior no encontrado");

            if (prestamoAnterior.Estado.Nombre is not "Activo" and not "Mora")
                throw new InvalidOperationException("Solo se pueden renovar préstamos activos o en mora");

            var cliente = await _clienteRepo.GetByIdAsync(prestamoAnterior.ClienteId, cancellationToken)
                ?? throw new InvalidOperationException("Cliente del préstamo anterior no encontrado");

            var clasificacionId = cliente.ClasificacionId;

            var permitirMora = await _reglaNegocioService.ObtenerValorAsync(clasificacionId, "Renovacion", "PermitirEnMora", false, cancellationToken);
            if (!permitirMora && prestamoAnterior.Estado.Nombre == "Mora")
                throw new InvalidOperationException("No se permite renovar préstamos en mora según la configuración");

            if (permitirMora && prestamoAnterior.Estado.Nombre == "Mora")
            {
                var diasMaximo = await _reglaNegocioService.ObtenerValorAsync(clasificacionId, "Renovacion", "DiasMoraMaximo", 0, cancellationToken);
                var hoyLocal = await _zonaHoraria.ObtenerHoyLocalAsync(cancellationToken: cancellationToken);
                var diasMora = CalcularDiasMora(prestamoAnterior, hoyLocal);
                if (diasMora > diasMaximo)
                    throw new InvalidOperationException($"El préstamo tiene {diasMora} días de mora, máximo permitido: {diasMaximo}");
            }

            var pctMinimo = await _reglaNegocioService.ObtenerValorAsync(clasificacionId, "Renovacion", "PorcentajeMinimoPagado", 0.50m, cancellationToken);
            var pctPagado = CalcularPorcentajePagado(prestamoAnterior);
            if (pctPagado < pctMinimo)
                throw new InvalidOperationException($"El préstamo solo tiene {pctPagado:P0} pagado, mínimo requerido: {pctMinimo:P0}");

            var montoDebeCubrirSaldo = await _reglaNegocioService.ObtenerValorAsync(clasificacionId, "Renovacion", "MontoDebeCubrirSaldo", true, cancellationToken);
            if (montoDebeCubrirSaldo && request.MontoAprobado < prestamoAnterior.SaldoCapital)
                throw new InvalidOperationException($"El monto aprobado C$ {request.MontoAprobado:N2} no cubre el saldo C$ {prestamoAnterior.SaldoCapital:N2}");

            var factorMaximo = await _reglaNegocioService.ObtenerValorAsync(clasificacionId, "Renovacion", "FactorMaximoMonto", 1.5m, cancellationToken);
            var montoMaximo = prestamoAnterior.SaldoCapital * factorMaximo;
            if (request.MontoAprobado > montoMaximo)
                throw new InvalidOperationException($"El monto aprobado excede el máximo permitido de C$ {montoMaximo:N2}");

            return prestamoAnterior;
        }

        private async Task<bool> VincularClienteExistentePorDocumentoAsync(SolicitudCredito solicitud, CancellationToken cancellationToken)
        {
            if (solicitud.ClienteId.HasValue || !solicitud.TipoDocumentoId.HasValue || string.IsNullOrWhiteSpace(solicitud.NumeroDocumento))
                return false;

            var existente = await _clienteRepo.GetByDocumentoAsync(
                solicitud.TipoDocumentoId.Value,
                solicitud.NumeroDocumento,
                cancellationToken);

            if (existente is null) return false;

            solicitud.ClienteId = existente.Id;
            return true;
        }

        private record ClienteResolucionResult(Cliente Cliente, bool VinculadoExistente);

        private async Task<ClienteResolucionResult> ObtenerOCrearClienteAsync(SolicitudCredito solicitud, string userId, CancellationToken cancellationToken)
        {
            if (solicitud.ClienteId.HasValue)
            {
                var clienteExistente = await _clienteRepo.GetByIdAsync(solicitud.ClienteId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("Cliente no encontrado");
                return new ClienteResolucionResult(clienteExistente, false);
            }

            if (!string.IsNullOrWhiteSpace(solicitud.NumeroDocumento) && solicitud.TipoDocumentoId.HasValue)
            {
                var existente = await _clienteRepo.GetByDocumentoAsync(solicitud.TipoDocumentoId.Value, solicitud.NumeroDocumento, cancellationToken);
                if (existente is not null)
                {
                    solicitud.ClienteId = existente.Id;
                    return new ClienteResolucionResult(existente, true);
                }
            }

            var tipoNatural = await _catalogoLookup.GetByNameAsync<TipoPersona>("Natural", cancellationToken);
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no disponible");

            var cliente = new Cliente
            {
                TenantId = tenantId,
                NombreCompleto = solicitud.NombreSolicitante!,
                NumeroDocumento = solicitud.NumeroDocumento!,
                Email = solicitud.Email,
                Telefono = solicitud.Telefono,
                Direccion = solicitud.Direccion,
                TipoDocumentoId = solicitud.TipoDocumentoId ?? tipoNatural.Id,
                TipoPersonaId = tipoNatural.Id,
                EsNacional = true,
                GestorId = solicitud.GestorId,
                Ubicacion = GeoExtensions.ToPoint(solicitud.Latitud, solicitud.Longitud),
                CreatedBy = userId,
            };

            await _clienteRepo.AddAsync(cliente, cancellationToken);
            return new ClienteResolucionResult(cliente, false);
        }

        #endregion

        #region Helpers

        private static DateTime CalcularFechaVencimiento(DateTime fechaInicio, int plazo, int diasPeriodo)
        {
            return diasPeriodo switch
            {
                30 => fechaInicio.AddMonths(plazo),
                _ => fechaInicio.AddDays(plazo * diasPeriodo),
            };
        }

        private static decimal CalcularPorcentajePagado(Prestamo prestamo)
        {
            if (prestamo.MontoAprobado == 0) return 0;
            var pagado = prestamo.MontoAprobado - prestamo.SaldoCapital;
            return pagado / prestamo.MontoAprobado;
        }

        private static int CalcularDiasMora(Prestamo prestamo, DateTime hoyLocal)
        {
            var primeraVencida = prestamo.PlanPagos
                .Where(p => p.EstadoCuota?.Nombre == "Vencida" || p.FechaVencimiento.Date < hoyLocal)
                .OrderBy(p => p.FechaVencimiento)
                .FirstOrDefault();

            if (primeraVencida is null) return 0;
            return (hoyLocal - primeraVencida.FechaVencimiento.Date).Days;
        }

        private async Task<string> GenerarContratoHtmlAsync(SolicitudCredito solicitud, Cliente cliente, Prestamo prestamo, List<PlanPago> planPagos, Prestamo? prestamoAnterior, string numeroContrato, decimal tasaMoratoria, CancellationToken cancellationToken)
        {
            var ultimaCuota = planPagos.LastOrDefault();
            var bienes = solicitud.BienesGarantia?.ToList() ?? [];
            var modelo = new ContratoModeloDto();
            ContratoInfoHelper.SetEmpresaDefaults(modelo);
            modelo.Cliente = new ClienteContratoDto
            {
                NombreCompleto = cliente.NombreCompleto,
                NumeroDocumento = cliente.NumeroDocumento,
            };
            ContratoInfoHelper.SetClienteDefaults(modelo.Cliente, solicitud.EstadoCivil, cliente.Direccion);
            modelo.Credito = new CreditoContratoDto
            {
                MontoCordobas = prestamo.MontoAprobado,
                TasaInteresMensual = prestamo.TasaInteres,
                TasaMoratoria = tasaMoratoria,
                MontoCuota = planPagos.FirstOrDefault()?.MontoCuota ?? 0,
                PlazoDiasOSemanas = prestamo.PlazoMeses,
                FechaInicio = prestamo.FechaDesembolso,
                FechaFinalizacion = ultimaCuota?.FechaVencimiento ?? prestamo.FechaVencimiento,
                TipoCuota = prestamo.TipoCuota?.Nombre ?? "Mensual",
            };
            modelo.Garantia = new GarantiaContratoDto
            {
                EsCasaHabitacion = bienes.Any(b => b.UbicacionGarantia == "Casa"),
                EsNegocioLocal = bienes.Any(b => b.UbicacionGarantia == "Negocio"),
                Items = bienes.Select(b => new GarantiaItemContratoDto
                {
                    ItemNumero = b.Item,
                    Descripcion = b.Descripcion,
                    MarcaModelo = b.MarcaModelo ?? "",
                    ValorEstimado = b.ValorEstimado,
                    EsNuevo = b.Condicion == "Nuevo",
                    EsUsado = b.Condicion == "Usado",
                }).ToList(),
                SumaTotalEstimada = bienes.Sum(b => b.ValorEstimado),
            };
            modelo.Cierre = new CierreContratoDto
            {
                Ciudad = ContratoInfoHelper.GetCiudadDefault(),
                FechaContrato = DateTime.UtcNow,
            };
            modelo.EsRenovacion = solicitud.TipoOperacion == SolicitudCreditoTipoOperacion.Renovacion;
            modelo.ContratoAnteriorNumero = prestamoAnterior?.Contrato?.NumeroContrato;
            modelo.SaldoAnterior = prestamoAnterior?.SaldoCapital;

            var tipoPrestamoNombre = solicitud.TipoPrestamo?.Nombre ?? "CreditoPersonal";
            var template = await _contratoTemplateRepo.GetActivaByTipoAsync(tipoPrestamoNombre, cancellationToken);

            if (template is not null)
                return ContratoHtmlGenerator.RenderizarPlantilla(template.ContenidoPlantilla, modelo);

            return ContratoHtmlGenerator.Generar(modelo);
        }

        private static long CalcularTamanioBase64(string base64)
        {
            var payload = base64;
            if (payload.Contains(','))
                payload = payload.Split(',')[1];

            var padding = payload.EndsWith("==") ? 2 : payload.EndsWith("=") ? 1 : 0;
            return (payload.Length * 3 / 4) - padding;
        }

        private async Task ValidarDocumentosRequeridosAsync(IEnumerable<string>? tipos, Guid? clienteId, CancellationToken cancellationToken)
        {
            var cedulasRegistradas = await ObtenerCedulasRegistradasAsync(clienteId, cancellationToken);
            await ValidarDocumentosRequeridosAsync(tipos, cedulasRegistradas, cancellationToken);
        }

        private async Task ValidarDocumentosRequeridosAsync(IEnumerable<string>? tipos, List<SolicitudDocumento> cedulasRegistradas, CancellationToken cancellationToken)
        {
            var cedulaObligatoria = await _reglaNegocioService.ObtenerValorAsync<bool?>(null, "Solicitud", "CedulaObligatoria", true, cancellationToken);
            if (cedulaObligatoria != true) return;

            var presentes = tipos?.ToHashSet(StringComparer.OrdinalIgnoreCase) ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Las fotos que el cliente ya tiene registradas cuentan como presentes:
            // en renovaciones no se le pide otra vez lo que ya esta en Garage.
            foreach (var registrada in cedulasRegistradas)
                presentes.Add(registrada.Tipo);

            var faltantes = new List<string>();
            if (!presentes.Contains("CedulaFrontal")) faltantes.Add("cédula frontal");
            if (!presentes.Contains("CedulaPosterior")) faltantes.Add("cédula posterior");

            if (faltantes.Count == 0) return;

            var mensaje = faltantes.Count == 1
                ? $"Debe adjuntar la foto de la {faltantes[0]}"
                : $"Debe adjuntar las fotos de la {string.Join(" y la ", faltantes)}";
            throw new InvalidOperationException(mensaje);
        }

        /// <summary>
        /// Tipos de foto de cedula (CedulaFrontal/CedulaPosterior) que el cliente ya tiene
        /// registrados en solicitudes anteriores. Las renovaciones los reutilizan en lugar
        /// de pedirle al gestor que vuelva a tomar las fotos.
        /// </summary>
        public async Task<List<string>> ObtenerTiposCedulaRegistradosAsync(Guid clienteId, CancellationToken cancellationToken = default)
        {
            var cedulas = await ObtenerCedulasRegistradasAsync(clienteId, cancellationToken);
            return cedulas.Select(c => c.Tipo).ToList();
        }

        /// <summary>
        /// Fotos de cedula que el cliente ya tiene registradas: primero sus documentos
        /// personales (relacion directa con el cliente, para siempre) y como fallback
        /// para datos capturados antes de que existiera ese repositorio, la ultima de
        /// sus solicitudes anteriores. Una renovacion las presenta en la solicitud
        /// nueva en lugar de pedir las fotos otra vez.
        /// </summary>
        private async Task<List<SolicitudDocumento>> ObtenerCedulasRegistradasAsync(Guid? clienteId, CancellationToken cancellationToken)
        {
            if (!clienteId.HasValue)
                return new List<SolicitudDocumento>();

            var resultado = new List<SolicitudDocumento>();

            // 1. Documentos propios del cliente: la relacion directa y permanente.
            var documentosCliente = await _clienteDocRepo.GetAllAsync(d => d.ClienteId == clienteId.Value, cancellationToken);
            foreach (var doc in documentosCliente.Where(d =>
                         string.Equals(d.Tipo, "CedulaFrontal", StringComparison.OrdinalIgnoreCase)
                      || string.Equals(d.Tipo, "CedulaPosterior", StringComparison.OrdinalIgnoreCase)))
            {
                resultado.Add(new SolicitudDocumento
                {
                    Tipo = doc.Tipo,
                    NombreArchivo = doc.NombreArchivo,
                    ContentType = doc.ContentType,
                    TamanioBytes = doc.TamanioBytes,
                    ObjectKey = doc.ObjectKey,
                    PublicUrl = doc.PublicUrl,
                    CreatedAt = doc.CreatedAt,
                });
            }

            // 2. Fallback historico: la ultima cedula de sus solicitudes anteriores,
            //    para clientes fotografiados antes de esta tabla.
            var previas = await _solicitudRepo.GetAllWithDetailsAsync(s => s.ClienteId == clienteId.Value, cancellationToken);
            resultado.AddRange(
                previas.SelectMany(s => s.Documentos)
                    .Where(d => (string.Equals(d.Tipo, "CedulaFrontal", StringComparison.OrdinalIgnoreCase)
                              || string.Equals(d.Tipo, "CedulaPosterior", StringComparison.OrdinalIgnoreCase))
                             && !string.IsNullOrWhiteSpace(d.ObjectKey)));

            return resultado
                .Where(d => !string.IsNullOrWhiteSpace(d.ObjectKey))
                .GroupBy(d => d.Tipo, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(d => d.CreatedAt).First())
                .ToList();
        }

        /// <summary>
        /// Deja los documentos personales de la solicitud (cedula, selfie) asociados al
        /// cliente. Idempotente por tipo: la captura mas reciente reemplaza a la
        /// anterior, asi el cliente siempre tiene disponible su ultima version sin
        /// depender de la solicitud que la capturo.
        /// </summary>
        private async Task VincularDocumentosPersonalesAsync(SolicitudCredito solicitud, Guid clienteId, string userId, CancellationToken cancellationToken)
        {
            var personales = solicitud.Documentos
                .Where(d => TiposDocumentosPersonales.Contains(d.Tipo, StringComparer.OrdinalIgnoreCase)
                            && !string.IsNullOrWhiteSpace(d.ObjectKey))
                .ToList();

            if (personales.Count == 0)
                return;

            var actuales = await _clienteDocRepo.GetAllAsync(d => d.ClienteId == clienteId, cancellationToken);

            foreach (var doc in personales)
            {
                var existente = actuales.FirstOrDefault(a => string.Equals(a.Tipo, doc.Tipo, StringComparison.OrdinalIgnoreCase));
                if (existente is not null)
                {
                    existente.NombreArchivo = doc.NombreArchivo;
                    existente.ContentType = doc.ContentType;
                    existente.TamanioBytes = doc.TamanioBytes;
                    existente.ObjectKey = doc.ObjectKey;
                    existente.PublicUrl = doc.PublicUrl;
                    existente.SolicitudCreditoId = solicitud.Id;
                    existente.UpdatedBy = userId;
                    existente.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    await _clienteDocRepo.AddAsync(new ClienteDocumento
                    {
                        TenantId = solicitud.TenantId,
                        ClienteId = clienteId,
                        Tipo = doc.Tipo,
                        NombreArchivo = doc.NombreArchivo,
                        ContentType = doc.ContentType,
                        TamanioBytes = doc.TamanioBytes,
                        ObjectKey = doc.ObjectKey,
                        PublicUrl = doc.PublicUrl,
                        SolicitudCreditoId = solicitud.Id,
                        CreatedBy = userId,
                    }, cancellationToken);
                }
            }
        }

        private static void ValidarDocumentos(List<SolicitudDocumentoDto>? documentos)
        {
            if (documentos is null || documentos.Count == 0) return;

            const long maxBytes = 2 * 1024 * 1024; // 2 MB
            foreach (var d in documentos)
            {
                if (string.IsNullOrWhiteSpace(d.Tipo))
                    throw new InvalidOperationException("El tipo de documento es requerido");

                if (string.IsNullOrWhiteSpace(d.Base64Contenido))
                    throw new InvalidOperationException("El contenido del documento es requerido");

                if (!d.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"El documento '{d.Tipo}' debe ser una imagen");

                if (CalcularTamanioBase64(d.Base64Contenido) > maxBytes)
                    throw new InvalidOperationException($"El documento '{d.Tipo}' excede el tamaño máximo de 2 MB");
            }
        }

        #endregion

        #region Mappers

        private static SolicitudCreditoDto MapToDto(SolicitudCredito s)
        {
            return new SolicitudCreditoDto
            {
                Id = s.Id,
                CodigoSolicitud = s.CodigoSolicitud,
                TipoOperacion = s.TipoOperacion,
                ClienteId = s.ClienteId,
                ClienteNombre = s.Cliente?.NombreCompleto ?? s.NombreSolicitante,
                ClienteDocumento = s.Cliente?.NumeroDocumento ?? s.NumeroDocumento,
                PrestamoId = s.PrestamoId,
                PrestamoCodigo = s.Prestamo?.Contrato?.NumeroContrato,
                NombreSolicitante = s.NombreSolicitante,
                TipoDocumentoId = s.TipoDocumentoId,
                TipoDocumentoNombre = s.TipoDocumento?.Nombre ?? s.Cliente?.TipoDocumento?.Nombre,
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
                LatitudNegocio = s.UbicacionNegocio?.Y,
                LongitudNegocio = s.UbicacionNegocio?.X,
                EsAsalariado = s.EsAsalariado,
                Empleador = s.Empleador,
                Puesto = s.Puesto,
                AntiguedadEmpleoMeses = s.AntiguedadEmpleoMeses,
                SalarioMensual = s.SalarioMensual,
                TelefonoEmpleo = s.TelefonoEmpleo,
                DiaCobro = s.DiaCobro,
                MontoSolicitado = s.MontoSolicitado,
                TipoCuotaId = s.TipoCuotaId,
                TipoCuotaNombre = s.TipoCuota?.Nombre ?? string.Empty,
                Plazo = s.Plazo,
                TasaInteres = s.TasaInteres,
                TipoTasa = s.TipoTasa,
                MetodoInteres = s.MetodoInteres,
                FrecuenciaPago = s.FrecuenciaPago,
                FechaInicioEstimada = s.FechaInicioEstimada,
                DiasExcluidosJson = s.DiasExcluidosJson,
                DiasEspecificosJson = s.DiasEspecificosJson,
                MonedaId = s.MonedaId,
                MonedaCodigo = s.Moneda?.Codigo ?? string.Empty,
                MonedaSimbolo = s.Moneda?.Simbolo ?? string.Empty,
                TipoPrestamoId = s.TipoPrestamoId,
                TipoPrestamoNombre = s.TipoPrestamo?.Nombre ?? string.Empty,
                EstadoId = s.EstadoId,
                EstadoNombre = s.Estado?.Nombre ?? string.Empty,
                GestorId = s.GestorId,
                FirmaBase64 = s.FirmaBase64,
                FirmaObjectKey = s.FirmaObjectKey,
                FirmaUrl = s.FirmaUrl,
                BienesGarantia = s.BienesGarantia.Select(b => new BienGarantiaDto
                {
                    Id = b.Id,
                    Item = b.Item,
                    UbicacionGarantia = b.UbicacionGarantia,
                    Descripcion = b.Descripcion,
                    MarcaModelo = b.MarcaModelo,
                    ValorEstimado = b.ValorEstimado,
                    Condicion = b.Condicion,
                }).ToList(),
                Documentos = s.Documentos.Select(d => new SolicitudDocumentoDto
                {
                    Id = d.Id,
                    SolicitudCreditoId = d.SolicitudCreditoId,
                    Tipo = d.Tipo,
                    NombreArchivo = d.NombreArchivo,
                    ContentType = d.ContentType,
                    ObjectKey = d.ObjectKey,
                    PublicUrl = d.PublicUrl,
                    TamanioBytes = d.TamanioBytes,
                    CreatedAt = d.CreatedAt,
                }).ToList(),
                MontoAprobado = s.MontoAprobado,
                TipoCuotaAprobadoId = s.TipoCuotaAprobadoId,
                TipoCuotaAprobadoNombre = s.TipoCuotaAprobado?.Nombre,
                PlazoAprobado = s.PlazoAprobado,
                TasaInteresAprobada = s.TasaInteresAprobada,
                FechaAprobacion = s.FechaAprobacion,
                AprobadoPor = s.AprobadoPor,
                MotivoRechazo = s.MotivoRechazo,
                CreatedAt = s.CreatedAt,
            };
        }

        private static PrestamoResultDto MapToPrestamoResult(Prestamo p)
        {
            return new PrestamoResultDto
            {
                Id = p.Id,
                Codigo = p.Codigo,
                SolicitudId = p.SolicitudId ?? Guid.Empty,
                ClienteId = p.ClienteId,
                ClienteNombre = p.Cliente?.NombreCompleto ?? string.Empty,
                TipoPrestamoId = p.TipoPrestamoId,
                TipoPrestamoNombre = p.TipoPrestamo?.Nombre ?? string.Empty,
                MontoAprobado = p.MontoAprobado,
                TasaInteres = p.TasaInteres,
                PlazoMeses = p.PlazoMeses,
                FechaDesembolso = p.FechaDesembolso,
                FechaVencimiento = p.FechaVencimiento,
                SaldoPendiente = p.SaldoPendiente,
                SaldoCapital = p.SaldoCapital,
                EstadoId = p.EstadoId,
                EstadoNombre = p.Estado?.Nombre ?? string.Empty,
                MonedaId = p.MonedaId,
                MonedaCodigo = p.Moneda?.Codigo ?? string.Empty,
                MonedaSimbolo = p.Moneda?.Simbolo ?? string.Empty,
                PlanPagos = p.PlanPagos.Select(pp => new PlanPagoDto
                {
                    NumeroCuota = pp.NumeroCuota,
                    FechaVencimiento = pp.FechaVencimiento,
                    MontoCuota = pp.MontoCuota,
                    Capital = pp.Capital,
                    Interes = pp.Interes,
                    SaldoRestante = pp.SaldoRestante ?? 0,
                    EstadoCuotaId = pp.EstadoCuotaId,
                    EstadoCuotaNombre = pp.EstadoCuota?.Nombre ?? string.Empty,
                }).ToList(),
            };
        }

        #endregion
    }
}
