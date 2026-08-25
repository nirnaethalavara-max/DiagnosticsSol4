using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Diagnostics.Shared.AuthDto;

namespace ClientDiagnostics.Services
{
    public interface IPatientService
    {
        // Метад вяртае спіс пацыентаў, альбо null, калі адбылася памылка сеткі
        Task<List<PatientLookupDto>?> GetPatientsLookupAsync(); // Праверце назву DTO (напрыклад PatientLookupDto ці PatientDto)

        // Метад для выдалення пацыента
        Task<bool> DeletePatientAsync(string cardNumber);
        Task<List<PatientLookupDto>?> GetAdminStatsAsync();
    }
}
