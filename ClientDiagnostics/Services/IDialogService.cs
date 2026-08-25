using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ClientDiagnostics.Services
{
    public interface IDialogService
    {
        void ShowError(string message, string title);
        void ShowWarning(string message, string title);
        bool Confirm(string message, string title); // Новы метад для Yes/No запытаў
    }
}
