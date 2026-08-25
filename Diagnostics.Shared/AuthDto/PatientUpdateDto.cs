using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Diagnostics.Shared.AuthDto
{
    public class PatientUpdateDto
    {
        public string PatientName { get; set; } = string.Empty;
        public long SpeciesId { get; set; }
        public long Age { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string Anamnesis { get; set; } = string.Empty;

        // Актуальны спіс тэстаў пасля рэдагавання лекарам
        public List<TestItemDto> SelectedTests { get; set; } = new List<TestItemDto>();
    }
}
