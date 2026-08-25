using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Diagnostics.Shared.AuthDto
{
    public class PatientLookupDto
    {
        public string CardNumber { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty; // Мянушка
        public string SpeciesName { get; set; } = string.Empty; // Назва віду (Сабака/Котка)
        public DateTime? TestDate { get; set; }
    }
}
