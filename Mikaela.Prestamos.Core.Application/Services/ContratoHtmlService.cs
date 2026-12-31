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
    }

    public class ContratoHtmlService : IContratoHtmlService
    {
        private readonly IContratoTemplateRepository _contratoTemplateRepo;
        private readonly IReglaNegocioService _reglaNegocioService;

        public ContratoHtmlService(IContratoTemplateRepository contratoTemplateRepo, IReglaNegocioService reglaNegocioService)
        {
            _contratoTemplateRepo = contratoTemplateRepo;
            _reglaNegocioService = reglaNegocioService;
        }

        public async Task<string> GenerarHtmlAsync(Prestamo prestamo, List<PlanPago> planPagos, SolicitudCredito? solicitud, CancellationToken cancellationToken = default)
        {
            // Todo lo que antes estaba quemado en ContratoInfoHelper ahora vive en
            // Parámetros Generales; los valores del helper quedan como respaldo cuando el
            // parámetro no está configurado. El nombre de la empresa es identidad general
            // (Empresa.Nombre) con compatibilidad hacia ReciboTicket.EmpresaNombre.
            var nombreEmpresa = await ObtenerParametroAsync("Empresa", "Nombre", cancellationToken)
                ?? await ObtenerParametroAsync("ReciboTicket", "EmpresaNombre", cancellationToken);
            var slogan = await ObtenerParametroAsync("Contrato", "EmpresaSlogan", cancellationToken);
            var acreedorRepresentante = await ObtenerParametroAsync("Contrato", "AcreedorRepresentante", cancellationToken);
            var acreedorCedula = await ObtenerParametroAsync("Contrato", "AcreedorCedula", cancellationToken);
            var acreedorDomicilio = await ObtenerParametroAsync("Contrato", "AcreedorDomicilio", cancellationToken);
            var estadoCivilDefault = await ObtenerParametroAsync("Contrato", "ClienteEstadoCivilDefault", cancellationToken);
            var profesionDefault = await ObtenerParametroAsync("Contrato", "ClienteProfesionDefault", cancellationToken);
            var ciudad = await ObtenerParametroAsync("Contrato", "Ciudad", cancellationToken);

            var cliente = prestamo.Cliente;
            var tasaMoratoria = cliente is not null
                ? await _reglaNegocioService.ObtenerValorAsync(cliente.ClasificacionId, "Prestamo", "TasaMoraDefault", 2.0m, cancellationToken)
                : 2.0m;
            var ultimaCuota = planPagos.LastOrDefault();
            var bienes = solicitud?.BienesGarantia?.ToList() ?? [];
            var modelo = new ContratoModeloDto();
            ContratoInfoHelper.SetEmpresaDefaults(modelo);
            if (!string.IsNullOrWhiteSpace(nombreEmpresa))
                modelo.EmpresaNombre = nombreEmpresa.Trim();
            if (!string.IsNullOrWhiteSpace(slogan))
                modelo.EmpresaSlogan = slogan.Trim();
            if (!string.IsNullOrWhiteSpace(acreedorRepresentante))
                modelo.Acreedor.Representante = acreedorRepresentante.Trim();
            if (!string.IsNullOrWhiteSpace(acreedorCedula))
                modelo.Acreedor.Cedula = acreedorCedula.Trim();
            if (!string.IsNullOrWhiteSpace(acreedorDomicilio))
                modelo.Acreedor.Domicilio = acreedorDomicilio.Trim();
            modelo.Cierre = new CierreContratoDto
            {
                Ciudad = string.IsNullOrWhiteSpace(ciudad) ? ContratoInfoHelper.GetCiudadDefault() : ciudad.Trim(),
                FechaContrato = DateTime.UtcNow,
            };
            modelo.EsRenovacion = false;
            modelo.Cliente = new ClienteContratoDto
            {
                NombreCompleto = cliente?.NombreCompleto ?? string.Empty,
                NumeroDocumento = cliente?.NumeroDocumento ?? string.Empty,
            };
            ContratoInfoHelper.SetClienteDefaults(modelo.Cliente, solicitud?.EstadoCivil ?? estadoCivilDefault, cliente?.Direccion);
            if (!string.IsNullOrWhiteSpace(profesionDefault))
                modelo.Cliente.ProfesionOficio = profesionDefault.Trim();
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
