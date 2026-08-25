using System;
using System.Collections.Generic;

namespace Diagnostics.Shared.Models
{
    public partial class Diagnosis
    {
        public Diagnosis()
        {
            States = new HashSet<State>();
            Tests = new HashSet<Test>();
        }

        public long Id { get; set; }
        public string Name { get; set; } = null!;

        public virtual ICollection<State> States { get; set; }
        public virtual ICollection<Test> Tests { get; set; }
    }
}
