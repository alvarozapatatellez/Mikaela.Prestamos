using Merakodesoft.Auth.ApiClient;
using Merakodesoft.Auth.Contracts.DTOs;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Repository;

namespace Mikaela.Prestamos.Api.Services
{
    /// <summary>
    /// Resuelve los gestores de cobranza del tenant enriquecidos con su usuario de Auth.
    /// Un gestor solo es válido para la carga de cartera si tiene un usuario real
    /// (userId de Auth) y ese usuario está activo.
    /// </summary>
    public class GestorDirectorio : IGestorDirectorio
    {
        private const int TamanoPagina = 1000;

        private readonly IGestorCobranzaRepository _gestorRepo;
        private readonly IAuthApiClient _auth;
        private readonly ILogger<GestorDirectorio> _logger;

        public GestorDirectorio(
            IGestorCobranzaRepository gestorRepo,
            IAuthApiClient auth,
            ILogger<GestorDirectorio> logger)
        {
            _gestorRepo = gestorRepo;
            _auth = auth;
            _logger = logger;
        }

        public async Task<IReadOnlyList<CarteraGestorDisponibleDto>> ObtenerDisponiblesAsync(CancellationToken cancellationToken = default)
        {
            var gestores = await _gestorRepo.GetAllAsync(cancellationToken);
            if (gestores.Count == 0)
                return Array.Empty<CarteraGestorDisponibleDto>();

            List<UserDto> usuarios;
            try
            {
                usuarios = await ObtenerUsuariosAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo consultar el directorio de usuarios de Auth para la carga de cartera");
                throw new InvalidOperationException(
                    "No se pudo consultar el directorio de usuarios de Auth. La carga se detiene para no vincular gestores sin usuario real.", ex);
            }

            var usuariosPorId = usuarios
                .GroupBy(u => u.UserId.ToString())
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var resultado = new List<CarteraGestorDisponibleDto>(gestores.Count);
            foreach (var gestor in gestores.OrderBy(g => g.NombreCompleto, StringComparer.OrdinalIgnoreCase))
                resultado.Add(Mapear(gestor, usuariosPorId));

            return resultado;
        }

        private static CarteraGestorDisponibleDto Mapear(GestorCobranza gestor, Dictionary<string, UserDto> usuariosPorId)
        {
            var dto = new CarteraGestorDisponibleDto
            {
                Id = gestor.Id,
                AuthUserId = gestor.AuthUserId,
                NombreCompleto = gestor.NombreCompleto,
                Telefono = gestor.Telefono,
                Email = gestor.Email,
            };

            if (usuariosPorId.TryGetValue(gestor.AuthUserId ?? string.Empty, out var usuario))
            {
                dto.Codigo = string.IsNullOrWhiteSpace(usuario.UserName) ? usuario.Email : usuario.UserName;
                dto.Email = string.IsNullOrWhiteSpace(usuario.Email) ? gestor.Email : usuario.Email;
                dto.NombreCompleto = string.IsNullOrWhiteSpace(usuario.FullName) ? gestor.NombreCompleto : usuario.FullName!;
                dto.Activo = usuario.IsActive;
                dto.Vinculado = true;
                if (!usuario.IsActive)
                    dto.Mensaje = "El usuario de Auth vinculado está inactivo.";
            }
            else
            {
                dto.Codigo = gestor.AuthUserId ?? string.Empty;
                dto.Activo = false;
                dto.Vinculado = false;
                dto.Mensaje = "El gestor no tiene un usuario de Auth válido vinculado.";
            }

            return dto;
        }

        private async Task<List<UserDto>> ObtenerUsuariosAsync(CancellationToken cancellationToken)
        {
            var todos = new List<UserDto>();
            var pagina = 1;

            while (true)
            {
                var respuesta = await _auth.Users.GetAllAsync(
                    new PagedFilterQuery { PageNumber = pagina, PageSize = TamanoPagina },
                    cancellationToken);

                var datos = respuesta?.Data;
                if (datos?.Items is null || datos.Items.Count == 0)
                    break;

                todos.AddRange(datos.Items);

                if (pagina >= datos.TotalPages)
                    break;

                pagina++;
            }

            return todos;
        }
    }
}
