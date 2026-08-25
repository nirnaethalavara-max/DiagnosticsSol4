using Refit;
using Diagnostics.Shared.AuthDto;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ClientDiagnostics.Infrastructure
{
    public interface IDictionaryApi
    {
        [Get("/api/dictionary/species")]
        Task<List<SpeciesDto>> GetSpeciesAsync();

        [Get("/api/dictionary/tests")]
        Task<List<TestDto>> GetAvailableTestsAsync();
    }
}