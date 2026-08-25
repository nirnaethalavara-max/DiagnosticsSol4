using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ClientDiagnostics.Infrastructure;
using Diagnostics.Shared.AuthDto;
using Microsoft.Extensions.Logging;
using Refit;

namespace ClientDiagnostics.Services
{
    public class PatientService : IPatientService
    {
        private readonly IPatientsApi _patientsApi;
        private readonly ILogger<PatientService> _logger;

        // DI-кантэйнер сам знойдзе проксі-стаб з Refit і падставіць сюды
        public PatientService(IPatientsApi patientsApi, ILogger<PatientService> logger)
        {
            _patientsApi = patientsApi;
            _logger = logger;
        }

        public async Task<List<PatientLookupDto>?> GetPatientsLookupAsync()
        {
            try
            {
                _logger.LogInformation("Загрузка спісу пацыентаў");
                var result = await _patientsApi.GetPatientsLookupAsync();
                _logger.LogInformation("Загружана {Count} пацыентаў", result?.Count ?? 0);
                return result;
            }
            catch (ApiException ex)
            {
                _logger.LogError(ex, "Памылка API пры загрузцы пацыентаў, код {StatusCode}", ex.StatusCode);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Памылка сеткі пры загрузцы пацыентаў");
                return null;
            }
        }

        public async Task<bool> DeletePatientAsync(string cardNumber)
        {
            try
            {
                await _patientsApi.DeletePatientAsync(cardNumber);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<List<PatientLookupDto>?> GetAdminStatsAsync()
        {
            try
            {
                // Дзякуючы вашаму AuthHeaderHandler, Refit сам прылепіць JWT-такен і праверыць ролю адміна на серверы!
                return await _patientsApi.GetAdminStatsAsync();
            }
            catch (ApiException ex)
            {
                System.Diagnostics.Debug.WriteLine($"Памылка API статыстыкі: {ex.Message}, Код: {ex.StatusCode}");
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Памылка сеткі пры загрузцы статыстыкі: {ex.Message}");
                return null;
            }
        }

    }
}
