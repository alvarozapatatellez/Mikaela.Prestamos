using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Services
{
    public static class PrestamoLocalMapper
    {
        public static PrestamoLocal FromDto(PrestamoDetalleDto dto)
        {
            var prestamo = new PrestamoLocal
            {
                Id = Guid.NewGuid(),
                ServerPrestamoId = dto.Id,
                Codigo = dto.Codigo,
                ClienteId = dto.ClienteId,
                ClienteNombre = dto.ClienteNombre,
                ClienteDocumento = dto.ClienteDocumento,
                ClienteTelefono = dto.ClienteTelefono,
                ClienteDireccion = dto.ClienteDireccion,
                TipoPrestamoNombre = dto.TipoPrestamoNombre,
                FechaDesembolso = dto.FechaDesembolso,
                FechaVencimiento = dto.FechaVencimiento,
                SaldoPendiente = dto.SaldoPendiente,
                SaldoCapital = dto.SaldoCapital,
                EstadoNombre = dto.EstadoNombre,
                MonedaSimbolo = dto.MonedaSimbolo,
                IsSynced = true,
                UpdatedAt = DateTime.UtcNow
            };

            foreach (var cuota in dto.PlanPagos)
            {
                prestamo.Cuotas.Add(new CuotaPrestamoLocal
                {
                    Id = Guid.NewGuid(),
                    PrestamoLocalId = prestamo.Id,
                    NumeroCuota = cuota.NumeroCuota,
                    FechaVencimiento = cuota.FechaVencimiento,
                    MontoCuota = cuota.MontoCuota,
                    Capital = cuota.Capital,
                    Interes = cuota.Interes,
                    SaldoRestante = cuota.SaldoRestante,
                    EstadoCuotaNombre = cuota.EstadoCuotaNombre
                });
            }

            return prestamo;
        }

        public static PrestamoDetalleDto ToDetalleDto(PrestamoLocal p)
        {
            return new PrestamoDetalleDto
            {
                Id = p.ServerPrestamoId,
                Codigo = p.Codigo,
                ClienteId = p.ClienteId,
                ClienteNombre = p.ClienteNombre,
                ClienteDocumento = p.ClienteDocumento,
                ClienteTelefono = p.ClienteTelefono,
                ClienteDireccion = p.ClienteDireccion,
                TipoPrestamoNombre = p.TipoPrestamoNombre,
                FechaDesembolso = p.FechaDesembolso,
                FechaVencimiento = p.FechaVencimiento,
                SaldoPendiente = p.SaldoPendiente,
                SaldoCapital = p.SaldoCapital,
                EstadoNombre = p.EstadoNombre,
                MonedaSimbolo = p.MonedaSimbolo,
                CreatedAt = p.UpdatedAt,
                PlanPagos = p.Cuotas
                    .OrderBy(c => c.NumeroCuota)
                    .Select(c => new PlanPagoDto
                    {
                        NumeroCuota = c.NumeroCuota,
                        FechaVencimiento = c.FechaVencimiento,
                        MontoCuota = c.MontoCuota,
                        Capital = c.Capital,
                        Interes = c.Interes,
                        SaldoRestante = c.SaldoRestante,
                        EstadoCuotaNombre = c.EstadoCuotaNombre
                    })
                    .ToList()
            };
        }
    }
}