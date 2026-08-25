using CommunityToolkit.Mvvm.Messaging.Messages;

namespace ClientDiagnostics.Messages;

// Паведамленне аб прымусовым выхадзе (пры 401)
public class ForceLogoutMessage : ValueChangedMessage<string>
{
    public ForceLogoutMessage(string reason) : base(reason)
    {
    }
}