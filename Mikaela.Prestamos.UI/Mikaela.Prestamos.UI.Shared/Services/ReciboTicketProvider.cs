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
            "Empresa.Nombre",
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
            decimal? nuevoSaldoPendiente,
            string? gestorNombreSugerido = null)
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
                    case "Empresa.Nombre":
                        // Identidad de la empresa: manda sobre el parámetro de recibo por
                        // compatibilidad, que solo los tenants viejos podrían tener puesto.
                        empresaNombre = string.IsNullOrWhiteSpace(empresaNombre) ? p.Valor : empresaNombre;
                        break;
                    case "ReciboTicket.EmpresaNombre":
                        empresaNombre ??= p.Valor;
                        break;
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
                && gestores is not null)
            {
                try
                {
                    var items = await gestores.GetAllAsync();
                    var usuarioIdTexto = usuario.UserId == Guid.Empty ? null : usuario.UserId.ToString();
                    nombreGestor = items
                        .FirstOrDefault(g => CoincideConUsuario(g, usuario, usuarioIdTexto))
                        ?.NombreCompleto;
                }
                catch
                {
                }
            }

            // La ruta trae el nombre del gestor resuelto por el servidor; no depende de la
            // lista Gestores_Read (que el rol gestor puede no tener). Último recurso antes del email.
            if (string.IsNullOrWhiteSpace(nombreGestor))
                nombreGestor = gestorNombreSugerido;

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

        private static bool CoincideConUsuario(GestorCobranzaDto gestor, UserInfo usuario, string? usuarioIdTexto)
        {
            if (Guid.TryParse(gestor.AuthUserId, out var authId)
                && usuario.UserId != Guid.Empty
                && authId == usuario.UserId)
                return true;

            if (usuarioIdTexto is not null
                && string.Equals(gestor.AuthUserId?.Trim(), usuarioIdTexto, StringComparison.OrdinalIgnoreCase))
                return true;

            return !string.IsNullOrWhiteSpace(usuario.Email)
                && string.Equals(gestor.AuthUserId?.Trim(), usuario.Email.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}