using System;
using System.Collections.Generic;

namespace Diagnostics.Shared.Models
{
    public partial class TestInterpretation
    {
        public long Id { get; set; }
        public long TestId { get; set; }
        public long SpeciesId { get; set; }
        public string? InterpretationName { get; set; }
        public long? ResultingStateId { get; set; }
        public long? NormId { get; set; }

        public virtual TestNorm? Norm { get; set; }
        public virtual State? ResultingState { get; set; }
        public virtual Species Species { get; set; } = null!;
        public virtual Test Test { get; set; } = null!;
    }
}
