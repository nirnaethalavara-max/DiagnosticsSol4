using Refit;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ClientDiagnostics.Infrastructure
{
    public interface IAuditApi
    {
        [Get("/api/management/logs")]
        Task<List<AuditLogDto>> GetAuditLogsAsync();
    }

    public class AuditLogDto
    {
        public long Id { get; set; }
        public long UserId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string ActionType { get; set; } = string.Empty;
        public string TableName { get; set; } = string.Empty;
        public long? RecordId { get; set; }
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
        public string? ChangeDate { get; set; }
    }
}