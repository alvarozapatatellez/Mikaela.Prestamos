namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public class PaisDto
    {
        public Guid PaisId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Nacionalidad { get; set; }
        public bool IsActive { get; set; }
    }

    public interface IAuthPaisProvider
    {
        Task<List<PaisDto>> GetAllAsync();
        Task<PaisDto?> GetByIdAsync(Guid id);
    }
}