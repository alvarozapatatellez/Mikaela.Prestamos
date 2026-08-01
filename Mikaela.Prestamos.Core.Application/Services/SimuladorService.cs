using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class SimuladorService : ISimuladorService
    {
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly ITenantContext _tenantContext;
        private readonly IZonaHorariaService _zonaHoraria;

        public SimuladorService(ICatalogoLookup catalogoLookup, ITenantContext tenantContext, IZonaHorariaService zonaHoraria)
        {
            _catalogoLookup = catalogoLookup;
            _tenantContext = tenantContext;
            _zonaHoraria = zonaHoraria;
        }

        public async Task<SimuladorCuotaResponse> CalcularAsync(SimuladorCuotaRequest request, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant no disponible");

            if (request.Monto <= 0)
                throw new InvalidOperationException("El monto debe ser mayor a cero");

            if (request.TasaInteres <= 0)
                throw new InvalidOperationException("La tasa de interés debe ser mayor a cero");

            var tipoCuota = await _catalogoLookup.GetByIdAsync<TipoCuota>(request.TipoCuotaId, cancellationToken)
                ?? throw new InvalidOperationException("Tipo de cuota no encontrado");

            var tipoPrestamo = await _catalogoLookup.GetByIdAsync<TipoPrestamo>(request.TipoPrestamoId, cancellationToken)
                ?? throw new InvalidOperationException("Tipo de préstamo no encontrado");

            int plazo;
            decimal montoCuota;

            if (request.Plazo.HasValue)
            {
                plazo = request.Plazo.Value;
                if (plazo <= 0)
                    throw new InvalidOperationException("El plazo debe ser mayor a cero");
                if (plazo > tipoPrestamo.PlazoMaximoMeses)
                    throw new InvalidOperationException($"El plazo máximo para '{tipoPrestamo.Nombre}' es {tipoPrestamo.PlazoMaximoMeses} cuotas");

                montoCuota = AmortizacionHelper.CalcularCuotaFija(request.Monto, request.TasaInteres, plazo, tipoCuota.PeriodosPorAnio);
            }
            else if (request.MontoCuotaDeseado.HasValue)
            {
                var cuotaDeseada = request.MontoCuotaDeseado.Value;
                if (cuotaDeseada <= 0)
                    throw new InvalidOperationException("El monto de cuota deseado debe ser mayor a cero");

                plazo = AmortizacionHelper.CalcularPlazoPorCuotaFija(request.Monto, request.TasaInteres, tipoCuota.PeriodosPorAnio, cuotaDeseada);
                if (plazo <= 0)
                    throw new InvalidOperationException("El monto de cuota deseado no es suficiente para cubrir los intereses");
                if (plazo > tipoPrestamo.PlazoMaximoMeses)
                    throw new InvalidOperationException($"Para esa cuota deseada el plazo excede el máximo de {tipoPrestamo.PlazoMaximoMeses} cuotas para '{tipoPrestamo.Nombre}'");

                montoCuota = AmortizacionHelper.CalcularCuotaFija(request.Monto, request.TasaInteres, plazo, tipoCuota.PeriodosPorAnio);
            }
            else
            {
                throw new InvalidOperationException("Debe enviar Plazo o MontoCuotaDeseado para realizar el cálculo");
            }

            // Fecha de desembolso para el simulador: mañana (o hoy).
            var fechaDesembolso = await _zonaHoraria.ObtenerHoyLocalAsync(tenantId, cancellationToken);

            var planPagos = AmortizacionHelper.CalcularAmortizacion(
                tenantId,
                Guid.Empty,
                request.Monto,
                request.TasaInteres,
                plazo,
                tipoCuota.DiasPeriodo,
                tipoCuota.PeriodosPorAnio,
                fechaDesembolso,
                Guid.Empty);

            var totalInteres = planPagos.Sum(p => p.Interes);
            var totalPagado = planPagos.Sum(p => p.MontoCuota);

            return new SimuladorCuotaResponse
            {
                Monto = request.Monto,
                TasaInteres = request.TasaInteres,
                Plazo = plazo,
                TipoCuotaId = tipoCuota.Id,
                TipoCuotaNombre = tipoCuota.Nombre,
                TipoPrestamoId = tipoPrestamo.Id,
                TipoPrestamoNombre = tipoPrestamo.Nombre,
                MontoCuota = montoCuota,
                TotalInteres = totalInteres,
                TotalPagado = totalPagado,
                PlanPagos = planPagos.Select(p => new SimuladorCuotaItemDto
                {
                    NumeroCuota = p.NumeroCuota,
                    FechaVencimiento = p.FechaVencimiento,
                    MontoCuota = p.MontoCuota,
                    Capital = p.Capital,
                    Interes = p.Interes,
                    SaldoRestante = p.SaldoRestante ?? 0,
                }).ToList(),
            };
        }
    }
}
