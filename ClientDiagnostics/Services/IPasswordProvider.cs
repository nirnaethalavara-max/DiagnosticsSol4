using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClientDiagnostics.Services
{
    public interface IPasswordProvider
    {
        string GetPassword();
        void Clear();
    }
}
