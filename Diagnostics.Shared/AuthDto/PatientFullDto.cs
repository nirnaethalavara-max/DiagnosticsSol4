using System;

namespace Diagnostics.Shared.AuthDto
{
    public class PatientFullDto
    {
        public string CardNumber { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public long? SpeciesId { get; set; }
        public string SpeciesName { get; set; } = string.Empty;
        public long? Age { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string Anamnesis { get; set; } = string.Empty;
        public DateTime? TestDate { get; set; } // апошняя дата візіту
    }
}