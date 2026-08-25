using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace Diagnostics.Infrastructure.Repositories
{
    public class SqlAuditLogRepository : IAuditLogRepository
    {
        private readonly DiagnosticsContext _context;

        public SqlAuditLogRepository(DiagnosticsContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<AuditLog>> GetAllWithDetailsAsync()
        {
            // Спампоўваем логі і праз Include адразу падцягваем поўны профіль карыстальніка (User)
            return await _context.AuditLogs
                .Include(l => l.User)
                .OrderByDescending(l => l.ChangeDate) // Спачатку самыя свежыя
                .ToListAsync();
        }
    }
}
