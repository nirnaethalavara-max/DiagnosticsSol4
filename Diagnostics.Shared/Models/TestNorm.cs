using System;
using System.Collections.Generic;

namespace Diagnostics.Shared.Models
{
    public partial class TestNorm
    {
        public TestNorm()
        {
            TestInterpretations = new HashSet<TestInterpretation>();
        }

        public long Id { get; set; }
        public long TestId { get; set; }
        public long SpeciesId { get; set; }
        public double? NormMin { get; set; }
        public double? NormMax { get; set; }

        public virtual Species Species { get; set; } = null!;
        public virtual Test Test { get; set; } = null!;
        public virtual ICollection<TestInterpretation> TestInterpretations { get; set; }
    }
}
