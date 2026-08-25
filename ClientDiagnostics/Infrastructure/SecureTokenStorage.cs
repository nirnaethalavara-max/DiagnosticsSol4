using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace ClientDiagnostics.Infrastructure;

public class SecureTokenStorage : ITokenStorage
{
    private readonly string _filePath;
    private readonly ILogger<SecureTokenStorage> _logger;

    // ============================================================
    // 1. ДАДАЁМ АБ'ЕКТ ДЛЯ БЛАКІРОЎКІ
    // ============================================================
    private readonly object _lockObject = new();

    public SecureTokenStorage(ILogger<SecureTokenStorage> logger)
    {
        _logger = logger;
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var appDir = Path.Combine(appData, "ClientDiagnostics");
        Directory.CreateDirectory(appDir);
        _filePath = Path.Combine(appDir, "token.dat");
    }

    public void SaveToken(string token)
    {
        lock (_lockObject)
        {
            try
            {
                var tokenBytes = Encoding.UTF8.GetBytes(token);
                var encryptedBytes = ProtectedData.Protect(tokenBytes, null, DataProtectionScope.CurrentUser);
                File.WriteAllBytes(_filePath, encryptedBytes);
                _logger.LogInformation("Токен захаваны");
            }
            catch (Exception ex)
            {
                // ============================================================
                // ЗМЕНА: ЛАГІРУЕМ І ГЛЫТАЕМ ВЫКЛЮЧЭННЕ (ЯК У GETTOKEN)
                // ============================================================
                _logger.LogError(ex, "Памылка захавання токена");
                // НЕ КІДАЕМ ВЫКЛЮЧЭННЕ ДАЛЕЙ
            }
        }
    }
    public string? GetToken()
    {
        // ============================================================
        // 3. БЛАКІРУЕМ ДОСТУП ДА ФАЙЛА
        // ============================================================
        lock (_lockObject)
        {
            try
            {
                if (!File.Exists(_filePath)) return null;

                var encryptedBytes = File.ReadAllBytes(_filePath);
                var tokenBytes = ProtectedData.Unprotect(encryptedBytes, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(tokenBytes);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    public void ClearToken()
    {
        // ============================================================
        // 4. БЛАКІРУЕМ ДОСТУП ДА ФАЙЛА
        // ============================================================
        lock (_lockObject)
        {
            if (File.Exists(_filePath))
            {
                try
                {
                    File.Delete(_filePath);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Памылка выдалення токена");
                }
            }
        }
    }
}