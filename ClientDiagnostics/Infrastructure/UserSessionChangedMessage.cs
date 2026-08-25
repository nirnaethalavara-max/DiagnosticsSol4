using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging.Messages;

namespace ClientDiagnostics.Messages;

// Паведамленне будзе перадаваць кортеж (Tuple) з FullName і RoleName
public class UserSessionChangedMessage : ValueChangedMessage<(string FullName, string RoleName)>
{
    public UserSessionChangedMessage((string FullName, string RoleName) value) : base(value)
    {
    }
}
