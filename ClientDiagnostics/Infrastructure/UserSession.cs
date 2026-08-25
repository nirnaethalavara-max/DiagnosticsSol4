using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ClientDiagnostics.Infrastructure
{
    public class UserSession : IUserSession, INotifyPropertyChanged
    {
        private string _username = string.Empty;
        private string _fullName = string.Empty;
        private string _roleName = string.Empty;

        public string Username
        {
            get => _username;
            set => SetField(ref _username, value);
        }

        public string FullName
        {
            get => _fullName;
            set => SetField(ref _fullName, value);
        }

        public string RoleName
        {
            get => _roleName;
            set => SetField(ref _roleName, value);
        }

        public bool IsAdminOrManager => RoleName == "Адміністратар" || RoleName == "Галоўны ўрач";

        public void Clear()
        {
            Username = string.Empty;
            FullName = string.Empty;
            RoleName = string.Empty;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}