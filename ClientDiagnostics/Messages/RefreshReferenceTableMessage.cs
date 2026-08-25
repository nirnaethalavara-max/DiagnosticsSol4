using CommunityToolkit.Mvvm.Messaging.Messages;

namespace ClientDiagnostics.Messages;

// Новае паведамленне: сігнал для табліцы, што трэба абнавіць дадзеныя
public class RefreshReferenceTableMessage : ValueChangedMessage<string>
{
    public RefreshReferenceTableMessage(string entityName) : base(entityName)
    {
    }
}
