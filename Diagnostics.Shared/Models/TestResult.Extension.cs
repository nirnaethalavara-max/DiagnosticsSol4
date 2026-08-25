using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Diagnostics.Shared.Models
{
    public partial class TestResult
    {
        // 1. Поле для прыгожай тэкставай назвы стану ("Норма", "Падвышаны" і г.д.)
        [NotMapped] // Гэты атрыбут ратуе ад памылак сумяшчальнасці з базай дадзеных SQLite!
        public string ConditionName { get; set; } = string.Empty;

        // 2. Поле для лічбавага статусу колеру (0-Normal, 1-High, 2-Low, 3-Unknown)
        [NotMapped]
        public int StatusId { get; set; } = 3; // Па дэфолце Unknown

        
    }
}
