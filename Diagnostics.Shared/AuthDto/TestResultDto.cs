using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Diagnostics.Shared.AuthDto
{
    public class TestResultDto
    {
        public long Id { get; set; }
        public long TestId { get; set; }
        public string TestName { get; set; } = string.Empty;
        public double ResultValue { get; set; }
        public string? TestDate { get; set; }
        public string? ConditionName { get; set; }
        public int? StatusId { get; set; }
        public string UnitOfMeasure { get; set; } = string.Empty;
    }
}
