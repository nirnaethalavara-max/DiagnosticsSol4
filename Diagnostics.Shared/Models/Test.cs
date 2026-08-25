using System;
using System.Collections.Generic;

namespace Diagnostics.Shared.Models
{
    public partial class Test
    {
        public Test()
        {
            TestInterpretations = new HashSet<TestInterpretation>();
            TestNorms = new HashSet<TestNorm>();
            TestResults = new HashSet<TestResult>();
            Diagnoses = new HashSet<Diagnosis>();
        }

        public long Id { get; set; }
        public string TestName { get; set; } = null!;
        public string UnitOfMeasure { get; set; } = null!;

        public virtual ICollection<TestInterpretation> TestInterpretations { get; set; }
        public virtual ICollection<TestNorm> TestNorms { get; set; }
        public virtual ICollection<TestResult> TestResults { get; set; }

        public virtual ICollection<Diagnosis> Diagnoses { get; set; }
    }
}
