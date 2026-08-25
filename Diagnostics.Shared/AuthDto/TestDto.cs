using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Diagnostics.Shared.AuthDto
{
    public class TestDto
    {
        public long Id { get; set; }
        public string TestName { get; set; } = string.Empty;
        public string UnitOfMeasure { get; set; } = string.Empty;
    }
}
