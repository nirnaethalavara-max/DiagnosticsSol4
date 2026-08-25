using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Diagnostics.Shared.AuthDto
{
    public class DiagnosticRequestDto
    {
        public string CardNumber { get; set; } = string.Empty;

        // Спіс ID аналізаў, якія ўрач адзначыў галачкамі (можа быць пустым)
        public List<long> SelectedRecordIds { get; set; } = new List<long>();
    }
}
