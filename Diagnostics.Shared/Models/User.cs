using System;
using System.Collections.Generic;

namespace Diagnostics.Shared.Models
{
    public partial class User
    {
        public User()
        {
            AuditLogs = new HashSet<AuditLog>();
            TestResults = new HashSet<TestResult>();
        }

        public long Id { get; set; }
        public string Login { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public long RoleId { get; set; }

        public virtual Role Role { get; set; } = null!;
        public virtual ICollection<AuditLog> AuditLogs { get; set; }
        public virtual ICollection<TestResult> TestResults { get; set; }
    }
}
