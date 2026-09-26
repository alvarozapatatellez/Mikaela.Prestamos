using System.Security.Claims;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.Api.Extensions
{
    public static class UserPermissionsExtensions
    {
        private static HashSet<string> GetPermissions(this ClaimsPrincipal? user)
            => (user?.Claims ?? Enumerable.Empty<Claim>())
                .Where(c => c.Type == "permission")
                .Select(c => c.Value)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        public static bool HasPermission(this ClaimsPrincipal? user, string permission)
            => user.GetPermissions().Contains(permission);

        public static bool HasAnyPermission(this ClaimsPrincipal? user, params string[] permissions)
            => user.GetPermissions().Intersect(permissions, StringComparer.OrdinalIgnoreCase).Any();

        /// <summary>
        /// Quita del resumen los bloques que el usuario no tiene permiso de ver, para que
        /// los datos ni siquiera viajen en la respuesta. El permiso maestro (Dashboard.Read)
        /// o la pertenencia al recurso completo habilitan todos los bloques.
        /// </summary>
        public static DashboardDto AplicarPermisos(this DashboardDto dto, ClaimsPrincipal? user)
        {
            var maestro = user.HasPermission(Permissions.Dashboard_Read);
            bool Bloque(string permiso) => maestro || user.HasPermission(permiso);

            if (!Bloque(Permissions.Dashboard_Clientes))
            {
                dto.TotalClientes = 0;
                dto.ClientesActivos = 0;
            }

            if (!Bloque(Permissions.Dashboard_Cartera))
            {
                dto.PrestamosActivos = 0;
                dto.PrestamosEnMora = 0;
                dto.PrestamosFinalizadosConSaldo = 0;
                dto.CarteraFinalizadosConSaldo = 0;
                dto.TotalCartera = 0;
                dto.CarteraEnMora = 0;
                dto.DesembolsosUltimosMeses = [];
                dto.DistribucionCartera = [];
                dto.MoraAlertas = [];
                dto.CuotasProximasMora = [];
            }

            if (!Bloque(Permissions.Dashboard_Solicitudes))
            {
                dto.SolicitudesPendientes = 0;
                dto.UltimasSolicitudes = [];
            }

            if (!Bloque(Permissions.Dashboard_Cobranza))
            {
                dto.PagosDelMes = 0;
                dto.PagosDelMesCount = 0;
                dto.GestionesDelDia = 0;
                dto.DesembolsosPendientes = 0;
                dto.UltimosPagos = [];
                dto.GestionesRecientes = [];
            }

            return dto;
        }
    }
}
