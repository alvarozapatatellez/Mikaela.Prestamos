using Mikaela.Prestamos.Core.Domain.Common;

namespace Mikaela.Prestamos.Core.Domain.Entities
{
    public class UserSupervisionAssignment : TenantEntity
    {
        public string SupervisorAuthUserId { get; set; } = string.Empty;
        public string SubordinateAuthUserId { get; set; } = string.Empty;
        public DateTime FechaAsignacion { get; set; } = DateTime.UtcNow;
    }
}
