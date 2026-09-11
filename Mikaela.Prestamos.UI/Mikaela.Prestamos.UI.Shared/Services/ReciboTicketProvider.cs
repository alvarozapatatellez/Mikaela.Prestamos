using Mikaela.Prestamos.UI.Shared.Models;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Construye el ticket de recibo de pago usando la configuración de ParametroGeneral
    /// (empresa, teléfono y conceptos) y el gestor autenticado. Es la fuente única para
    /// cualquier punto de la aplicación que muestre o imprima el recibo: ejecución de ruta,
    /// gestión de pago, historial del préstamo, registro desde visita y listado administrativo.
    /// </summary>
    public static class ReciboTicketProvider
    {
        private static readonly string[] Claves =
        {
            "ReciboTicket.EmpresaNombre",
            "ReciboTicket.EmpresaTelefono",
            "ReciboTicket.ConceptoAbono",
            "ReciboTicket.ConceptoCancelacion",
        };

        public static async Task<ReciboImpresionDto> CrearAsync(
            IParametroGeneralService parametros,
            IAuthService auth,
            IGestorCobranzaService? gestores,
            PrestamoDetalleDto? prestamo,
            PagoDto pago,
            decimal? nuevoSaldoPendiente)
        {
            string? empresa = null;
            string? telefono = null;
            string? conceptoAbono = null;
            string? conceptoCancelacion = null;

            foreach (var clave in Claves)
            {
                var p = await parametros.GetByClaveAsync(clave);
                if (p is null) continue;

                switch (clave)
                {
                    case "ReciboTicket.EmpresaNombre": empresa = p.Valor; break;
                    case "ReciboTicket.EmpresaTelefono": telefono = p.Valor; break;
                    case "ReciboTicket.ConceptoAbono": conceptoAbono = p.Valor; break;
                    case "ReciboTicket.ConceptoCancelacion": conceptoCancelacion = p.Valor; break;
                }
            }

            var usuario = await auth.GetCurrentUserAsync();
            string nombreEmpresa = string.IsNullOrWhiteSpace(empresa)
                ? usuario?.TenantName ?? string.Empty
                : empresa;

            var nombreGestor = usuario?.FullName;
            if (string.IsNullOrWhiteSpace(nombreGestor)
                && usuario is not null
                && usuario.UserId != Guid.Empty
                && gestores is not null)
            {
                try
                {
                    var items = await gestores.GetAllAsync();
                    var usuarioIdTexto = usuario.UserId.ToString();
                    nombreGestor = items
                        .FirstOrDefault(g => CoincideConUsuario(g, usuario, usuarioIdTexto))
                        ?.NombreCompleto;
                }
                catch
                {
                }
            }

            if (string.IsNullOrWhiteSpace(nombreGestor))
                nombreGestor = usuario?.Email;

            return ReciboTicketBuilder.Construir(
                nombreEmpresa,
                telefono ?? string.Empty,
                conceptoAbono ?? "Abono de crédito",
                conceptoCancelacion ?? "Cancelación total",
                prestamo,
                pago,
                nuevoSaldoPendiente,
                nombreGestor ?? string.Empty);
        }

        private static bool CoincideConUsuario(GestorCobranzaDto gestor, UserInfo usuario, string usuarioIdTexto)
        {
            if (Guid.TryParse(gestor.AuthUserId, out var authId) && authId == usuario.UserId)
                return true;

            return string.Equals(gestor.AuthUserId?.Trim(), usuarioIdTexto, StringComparison.OrdinalIgnoreCase)
                || string.Equals(gestor.AuthUserId?.Trim(), usuario.Email.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}