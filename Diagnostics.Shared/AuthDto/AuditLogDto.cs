using System;
using System.Text.RegularExpressions;

namespace Diagnostics.Shared.Dto
{
    public class AuditLogDto
    {
        public long Id { get; set; }
        public long? UserId { get; set; }
        public string DoctorName { get; set; } = null!;
        public string ActionType { get; set; } = null!;
        public string TableName { get; set; } = null!;
        public long? RecordId { get; set; }
        public string? ChangeDate { get; set; }

        // Клас сам трансфармуе абракадабру пры прысваенні значэння
        private string? _oldValue;
        public string? OldValue
        {
            get => _oldValue;
            set => _oldValue = DecodeUnicode(value);
        }

        private string? _newValue;
        public string? NewValue
        {
            get => _newValue;
            set => _newValue = DecodeUnicode(value);
        }

        private string? DecodeUnicode(string? value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            try { return Regex.Unescape(value); }
            catch { return value; }
        }
    }
}
