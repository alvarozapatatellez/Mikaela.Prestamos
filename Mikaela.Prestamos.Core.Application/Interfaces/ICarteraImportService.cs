using System.Threading;
using System.Threading.Tasks;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface ICarteraImportService
    {
        /// <summary>
        /// Valida un archivo .xlsx de carga inicial de cartera sin escribir nada:
        /// parsea, resuelve catálogos y reporta errores por fila.
        /// </summary>
        Task<CarteraImportResultDto> ValidarAsync(byte[] archivo, CancellationToken cancellationToken = default);

        /// <summary>
        /// Procesa un archivo .xlsx de carga inicial de cartera y materializa
        /// gestores, clientes, préstamos, plan de pagos y pagos históricos.
        /// </summary>
        Task<CarteraImportResultDto> ImportarAsync(byte[] archivo, CancellationToken cancellationToken = default);
    }
}
