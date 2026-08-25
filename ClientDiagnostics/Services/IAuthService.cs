using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClientDiagnostics.Services
{
    public interface IAuthService
    {
        // Метад для ўваходу. Вяртае true, калі ўваход паспяховы.
        Task<bool> LoginAsync(string username, string password);

        // Метад для рэгістрацыі. Вяртае true, калі рэгістрацыя паспяховая.
        Task<bool> RegisterAsync(string login, string password, string fullName);
    }
}
