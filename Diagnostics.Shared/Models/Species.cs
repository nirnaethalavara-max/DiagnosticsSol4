using System;
using System.Collections.Generic;

namespace Diagnostics.Shared.Models
{
    public partial class Species
    {
        public Species()
        {
            TestInterpretations = new HashSet<TestInterpretation>();
            TestNorms = new HashSet<TestNorm>();
            TestResults = new HashSet<TestResult>();
        }

        public long Id { get; set; }
        public string Name { get; set; } = null!;

        public virtual ICollection<TestInterpretation> TestInterpretations { get; set; }
        public virtual ICollection<TestNorm> TestNorms { get; set; }
        public virtual ICollection<TestResult> TestResults { get; set; }
    }
}
