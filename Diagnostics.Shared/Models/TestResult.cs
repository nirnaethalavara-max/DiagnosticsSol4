using System;
using System.Collections.Generic;

namespace Diagnostics.Shared.Models
{
    public partial class TestResult
    {
        public long Id { get; set; }
        public string CardNumber { get; set; } = null!;
        public string PatientName { get; set; } = null!;
        public long SpeciesId { get; set; }
        public long TestId { get; set; }
        public double ResultValue { get; set; }
        public string? TestDate { get; set; }
        public long? DoctorId { get; set; }
        public long? Age { get; set; }
        public string? Gender { get; set; }
        public string? Anamnesis { get; set; }

        public virtual User? Doctor { get; set; }
        public virtual Species Species { get; set; } = null!;
        public virtual Test Test { get; set; } = null!;

    }
}
