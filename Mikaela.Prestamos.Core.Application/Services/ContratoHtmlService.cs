using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface IContratoHtmlService
    {
        /// <summary>
        /// Renderiza el contrato del préstamo con la plantilla activa del tipo de préstamo
        /// (o el generador genérico si no hay plantilla). La solicitud aporta las garantías
        /// declaradas y el estado civil; si es null (cartera importada) se genera sin
        /// garantías y con los valores por defecto.
        /// </summary>
        Task<string> GenerarHtmlAsync(Prestamo prestamo, List<PlanPago> planPagos, SolicitudCredito? solicitud, CancellationToken cancellationToken = default);

        /// <summary>Variante con los parámetros precargados, para regeneraciones masivas.</summary>
        Task<string> GenerarHtmlAsync(Prestamo prestamo, List<PlanPago> planPagos, SolicitudCredito? solicitud, ContratoValores valores, CancellationToken cancellationToken = default);

        /// <summary>Lee una sola vez los parámetros de contrato, para regeneraciones masivas.</summary>
        Task<ContratoValores> CargarValoresAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>Parámetros de contrato resueltos (módulo Contrato + Empresa.Nombre).</summary>
    public record ContratoValores(
        string? NombreEmpresa,
        string? Slogan,
        string? AcreedorRepresentante,
        string? AcreedorCedula,
        string? AcreedorDomicilio,
        string? EstadoCivilDefault,
        string? ProfesionDefault,
        string? Ciudad);

    public class ContratoHtmlService : IContratoHtmlService
    {
        private readonly IContratoTemplateRepository _contratoTemplateRepo;
        private readonly IReglaNegocioService _reglaNegocioService;

        public ContratoHtmlService(IContratoTemplateRepository contratoTemplateRepo, IReglaNegocioService reglaNegocioService)
        {
            _contratoTemplateRepo = contratoTemplateRepo;
            _reglaNegocioService = reglaNegocioService;
        }

        public async Task<ContratoValores> CargarValoresAsync(CancellationToken cancellationToken = default)
        {
            // El nombre de la empresa es identidad general (Empresa.Nombre) con
            // compatibilidad hacia ReciboTicket.EmpresaNombre.
            var nombreEmpresa = await ObtenerParametroAsync("Empresa", "Nombre", cancellationToken)
                ?? await ObtenerParametroAsync("ReciboTicket", "EmpresaNombre", cancellationToken);

            return new ContratoValores(
                NombreEmpresa: nombreEmpresa,
                Slogan: await ObtenerParametroAsync("Contrato", "EmpresaSlogan", cancellationToken),
                AcreedorRepresentante: await ObtenerParametroAsync("Contrato", "AcreedorRepresentante", cancellationToken),
                AcreedorCedula: await ObtenerParametroAsync("Contrato", "AcreedorCedula", cancellationToken),
                AcreedorDomicilio: await ObtenerParametroAsync("Contrato", "AcreedorDomicilio", cancellationToken),
                EstadoCivilDefault: await ObtenerParametroAsync("Contrato", "ClienteEstadoCivilDefault", cancellationToken),
                ProfesionDefault: await ObtenerParametroAsync("Contrato", "ClienteProfesionDefault", cancellationToken),
                Ciudad: await ObtenerParametroAsync("Contrato", "Ciudad", cancellationToken));
        }

        public async Task<string> GenerarHtmlAsync(Prestamo prestamo, List<PlanPago> planPagos, SolicitudCredito? solicitud, CancellationToken cancellationToken = default)
        {
            return await GenerarHtmlAsync(prestamo, planPagos, solicitud, await CargarValoresAsync(cancellationToken));
        }

        public async Task<string> GenerarHtmlAsync(Prestamo prestamo, List<PlanPago> planPagos, SolicitudCredito? solicitud, ContratoValores valores, CancellationToken cancellationToken = default)
        {
            var cliente = prestamo.Cliente;
            var tasaMoratoria = cliente is not null
                ? await _reglaNegocioService.ObtenerValorAsync(cliente.ClasificacionId, "Prestamo", "TasaMoraDefault", 2.0m, cancellationToken)
                : 2.0m;
            var ultimaCuota = planPagos.LastOrDefault();
            var bienes = solicitud?.BienesGarantia?.ToList() ?? [];
            var modelo = new ContratoModeloDto();
            ContratoInfoHelper.SetEmpresaDefaults(modelo);
            if (!string.IsNullOrWhiteSpace(valores.NombreEmpresa))
                modelo.EmpresaNombre = valores.NombreEmpresa.Trim();
            if (!string.IsNullOrWhiteSpace(valores.Slogan))
                modelo.EmpresaSlogan = valores.Slogan.Trim();
            if (!string.IsNullOrWhiteSpace(valores.AcreedorRepresentante))
                modelo.Acreedor.Representante = valores.AcreedorRepresentante.Trim();
            if (!string.IsNullOrWhiteSpace(valores.AcreedorCedula))
                modelo.Acreedor.Cedula = valores.AcreedorCedula.Trim();
            if (!string.IsNullOrWhiteSpace(valores.AcreedorDomicilio))
                modelo.Acreedor.Domicilio = valores.AcreedorDomicilio.Trim();
            modelo.Cierre = new CierreContratoDto
            {
                Ciudad = string.IsNullOrWhiteSpace(valores.Ciudad) ? ContratoInfoHelper.GetCiudadDefault() : valores.Ciudad.Trim(),
                FechaContrato = DateTime.UtcNow,
            };
            modelo.EsRenovacion = false;
            modelo.Cliente = new ClienteContratoDto
            {
                NombreCompleto = cliente?.NombreCompleto ?? string.Empty,
                NumeroDocumento = cliente?.NumeroDocumento ?? string.Empty,
            };
            ContratoInfoHelper.SetClienteDefaults(modelo.Cliente, solicitud?.EstadoCivil ?? valores.EstadoCivilDefault, cliente?.Direccion);
            if (!string.IsNullOrWhiteSpace(valores.ProfesionDefault))
                modelo.Cliente.ProfesionOficio = valores.ProfesionDefault.Trim();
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

            // El tipo lo decide la solicitud si existe; si no (importados), el del préstamo.
            var tipoPrestamoNombre = solicitud?.TipoPrestamo?.Nombre ?? prestamo.TipoPrestamo?.Nombre ?? "CreditoPersonal";
            var template = await _contratoTemplateRepo.GetActivaByTipoAsync(tipoPrestamoNombre, cancellationToken);

            if (template is not null)
                return ContratoHtmlGenerator.RenderizarPlantilla(template.ContenidoPlantilla, modelo);

            return ContratoHtmlGenerator.Generar(modelo);
        }

        /// <summary>Lee un parámetro general (o su regla por clasificación si existiera); null si no está configurado.</summary>
        private async Task<string?> ObtenerParametroAsync(string categoria, string clave, CancellationToken cancellationToken)
            => await _reglaNegocioService.ObtenerValorAsync<string?>(null, categoria, clave, null, cancellationToken);
    }
}
