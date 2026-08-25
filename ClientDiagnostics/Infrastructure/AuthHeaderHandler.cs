using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using ClientDiagnostics.Messages;

namespace ClientDiagnostics.Infrastructure;

public class AuthHeaderHandler : DelegatingHandler
{
    private readonly ITokenStorage _tokenStorage;
    
    public AuthHeaderHandler(ITokenStorage tokenStorage)
    {
        _tokenStorage = tokenStorage;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // 1. Дастаем токен
        string? token = _tokenStorage.GetToken();

        // 2. Дадаем токен у загалоўкі, калі ёсць
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        // 3. Адпраўляем запыт
        var response = await base.SendAsync(request, cancellationToken);

        // ============================================================
        // НОВАЕ: Правяраем код адказу 401 (Unauthorized)
        // ============================================================
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            // Чысцім токен (ён пратэрмінаваны)
            _tokenStorage.ClearToken();

            // Адпраўляем сігнал аб прымусовым выхадзе
            WeakReferenceMessenger.Default.Send(new ForceLogoutMessage("Токен пратэрмінаваны"));
        }

        return response;
    }
}