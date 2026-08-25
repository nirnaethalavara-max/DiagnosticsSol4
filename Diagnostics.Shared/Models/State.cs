using System;
using System.Collections.Generic;

namespace Diagnostics.Shared.Models
{
    public partial class State
    {
        public State()
        {
            TestInterpretations = new HashSet<TestInterpretation>();
            Diagnoses = new HashSet<Diagnosis>();
        }

        public long Id { get; set; }
        public string Name { get; set; } = null!;

        public virtual ICollection<TestInterpretation> TestInterpretations { get; set; }

        public virtual ICollection<Diagnosis> Diagnoses { get; set; }
    }
}
