using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClientDiagnostics.Infrastructure
{
    public interface ITokenStorage
    {
        /// <summary>Захоўвае токен (шыфруе перад запісам)</summary>
        void SaveToken(string token);

        /// <summary>Атрымлівае захаваны токен або null, калі няма</summary>
        string? GetToken();

        /// <summary>Выдаляе захаваны токен (пры выхадзе)</summary>
        void ClearToken();
    }
}
