using Diagnostics.Shared.Models;

namespace Diagnostics.Infrastructure.Interfaces
{
    public interface IAuditLogRepository
    {
        // Метад для атрымання ўсіх логаў з імёнамі дактароў
        Task<IEnumerable<AuditLog>> GetAllWithDetailsAsync();
    }
}
