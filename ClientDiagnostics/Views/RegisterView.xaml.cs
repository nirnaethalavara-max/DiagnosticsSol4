using System.Windows.Controls;
using ClientDiagnostics.Services;

namespace ClientDiagnostics.Views;

public partial class RegisterView : UserControl, IPasswordProvider
{
    public RegisterView()
    {
        InitializeComponent();
    }

    // 1. Аддаем пароль у ViewModel
    public string GetPassword() => TxtRegisterPassword.Password;

    // 2. Сціраем пароль пасля рэгістрацыі (як і было ў тваім старым кодзе)
    public void Clear()
    {
        TxtRegisterPassword.Password = string.Empty;
    }
}
