using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;

namespace Diagnostics.Infrastructure.Interfaces
{
    public interface ITestResultRepository
    {
        // 2. Знайсці ўсе запісы канкрэтнага пацыента па нумары карткі для выдалення
        Task<IEnumerable<TestResult>> GetByCardNumberAsync(string cardNumber);
        Task<IEnumerable<PatientLookupDto>> GetVisitsForLastMonthAsync(string fromDateIso);

        // 3. Выдаліць пачак запісаў з памяці
        void RemoveRange(IEnumerable<TestResult> entities);
        Task<TestResult?> GetByIdAsync(long id);
        Task<IEnumerable<PatientLookupDto>> GetUniquePatientsAsync();
        Task AddAsync(TestResult entity);
    }
}
