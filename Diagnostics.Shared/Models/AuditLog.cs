using System;
using System.Collections.Generic;

namespace Diagnostics.Shared.Models
{
    public partial class AuditLog
    {
        public long Id { get; set; }
        public long UserId { get; set; }
        public string? ActionType { get; set; }
        public string? TableName { get; set; }
        public long? RecordId { get; set; }
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
        public string? ChangeDate { get; set; }

        public virtual User User { get; set; } = null!;
    }
}
