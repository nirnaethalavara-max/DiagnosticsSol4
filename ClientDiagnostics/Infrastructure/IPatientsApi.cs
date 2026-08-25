using Refit;
using Diagnostics.Shared.AuthDto;

namespace ClientDiagnostics.Infrastructure
{
    public interface IPatientsApi
    {
        [Get("/api/patients/lookup")]
        Task<List<PatientLookupDto>> GetPatientsLookupAsync();

        [Delete("/api/patients/{cardNumber}")]
        Task DeletePatientAsync(string cardNumber);

        [Get("/api/patients/admin-stats")]
        Task<List<PatientLookupDto>> GetAdminStatsAsync();

        // ============================================================
        // НОВЫЯ МЕТАДЫ ДЛЯ СТВАРЭННЯ/РЭДАГАВАННЯ
        // ============================================================
        [Post("/api/patients")]
        Task CreatePatientAsync([Body] CreatePatientWithTestsDto dto);

        [Put("/api/patients/{cardNumber}")]
        Task UpdatePatientAsync(string cardNumber, [Body] PatientUpdateDto dto);

        [Get("/api/patients/history/{cardNumber}")]
        Task<List<TestResultDto>> GetPatientHistoryAsync(string cardNumber);
        [Get("/api/patients/exists/{cardNumber}")]
        Task<bool> CheckCardNumberExistsAsync(string cardNumber);
        [Delete("/api/patients/record/{id}")]
        Task DeleteSingleRecordAsync(long id);
        [Get("/api/patients/{cardNumber}/full")]
        Task<PatientFullDto> GetPatientFullAsync(string cardNumber);

    }
}