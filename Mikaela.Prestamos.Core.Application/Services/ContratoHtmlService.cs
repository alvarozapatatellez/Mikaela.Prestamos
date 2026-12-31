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
            // El nombre de la empresa lo manda el parámetro general (el mismo que usa el
            // encabezado del recibo); el valor quemado de SetEmpresaDefaults es solo el
            // respaldo si el parámetro no está configurado.
            var nombreEmpresa = await _reglaNegocioService.ObtenerValorAsync<string?>(null, "ReciboTicket", "EmpresaNombre", null, cancellationToken);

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
            modelo.Cliente = new ClienteContratoDto
            {
                NombreCompleto = cliente?.NombreCompleto ?? string.Empty,
                NumeroDocumento = cliente?.NumeroDocumento ?? string.Empty,
            };
            ContratoInfoHelper.SetClienteDefaults(modelo.Cliente, solicitud?.EstadoCivil ?? "Soltero", cliente?.Direccion);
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
            modelo.EsRenovacion = false;

            // El tipo lo decide la solicitud si existe; si no (importados), el del préstamo.
            var tipoPrestamoNombre = solicitud?.TipoPrestamo?.Nombre ?? prestamo.TipoPrestamo?.Nombre ?? "CreditoPersonal";
            var template = await _contratoTemplateRepo.GetActivaByTipoAsync(tipoPrestamoNombre, cancellationToken);

            if (template is not null)
                return ContratoHtmlGenerator.RenderizarPlantilla(template.ContenidoPlantilla, modelo);

            return ContratoHtmlGenerator.Generar(modelo);
        }
    }
}
