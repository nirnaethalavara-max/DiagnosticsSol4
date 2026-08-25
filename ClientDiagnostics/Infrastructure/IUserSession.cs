using System;
using System.ComponentModel;

namespace ClientDiagnostics.Infrastructure
{
    public interface IUserSession : INotifyPropertyChanged
    {
        string Username { get; set; }
        string FullName { get; set; }
        string RoleName { get; set; }
        bool IsAdminOrManager { get; }
        void Clear();
    }
}