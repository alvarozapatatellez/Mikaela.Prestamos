using Microsoft.Extensions.DependencyInjection;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Application.Services;

namespace Mikaela.Prestamos.Core.Application.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplicationServices(
            this IServiceCollection services)
        {
            services.AddScoped<IClienteService, ClienteService>();
            services.AddScoped<ISolicitudPrestamoService, SolicitudPrestamoService>();
            services.AddScoped<IPagoService, PagoService>();
            services.AddScoped<IPrestamoService, PrestamoService>();
            services.AddScoped<IContratoService, ContratoService>();
            services.AddScoped<IConsecutivoService, ConsecutivoService>();
            services.AddScoped<IReglaNegocioService, ReglaNegocioService>();
            services.AddScoped<ISolicitudCreditoService, SolicitudCreditoService>();
            services.AddScoped<ISimuladorService, SimuladorService>();
            services.AddScoped<IGestorCobranzaService, GestorCobranzaService>();
            services.AddScoped<IRutaVisitaService, RutaVisitaService>();
            services.AddScoped<IGestionCobranzaService, GestionCobranzaService>();
            services.AddScoped<IGestionClienteService, GestionClienteService>();
            services.AddScoped<IRegistroGestionService, RegistroGestionService>();
            services.AddScoped<ICierreDiarioService, CierreDiarioService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IGeoService, GeoService>();
            services.AddScoped<ManualTipoCambioProvider>();
            services.AddScoped<ITipoCambioProviderFactory, TipoCambioProviderFactory>();
            services.AddScoped<ITipoCambioService, TipoCambioService>();
            services.AddScoped<ISupervisorGestorService, SupervisorGestorService>();
            services.AddScoped<ISupervisorService, SupervisorService>();
            services.AddScoped<ISolicitudVencimientoService, SolicitudVencimientoService>();
            services.AddScoped<IMoraService, MoraService>();
            services.AddScoped<IGeocercaService, GeocercaService>();
            services.AddScoped<IGeneradorRutasCobroService, GeneradorRutasCobroService>();
            services.AddScoped<IZonaHorariaService, ZonaHorariaService>();
            services.AddScoped<IContratoTemplateService, ContratoTemplateService>();
            services.AddScoped<IContratoHtmlService, ContratoHtmlService>();
            services.AddScoped<ISolicitudDocumentoService, SolicitudDocumentoService>();
            services.AddScoped<INotificacionService, NotificacionService>();
            services.AddScoped<IVisitaPagoService, VisitaPagoService>();
            services.AddScoped<IRutaEstadisticasService, RutaEstadisticasService>();
            services.AddScoped<IIndicadoresService, IndicadoresService>();
            services.AddScoped<ICarteraImportService, CarteraImportService>();
            services.AddScoped<ICarteraReportesService, CarteraReportesService>();

            return services;
        }
    }
}
