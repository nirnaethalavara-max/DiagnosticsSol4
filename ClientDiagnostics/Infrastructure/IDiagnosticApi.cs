using Refit;
using Diagnostics.Shared.AuthDto;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ClientDiagnostics.Infrastructure
{
    public interface IDiagnosticApi
    {
        [Post("/api/diagnostic/analyze")]
        Task<List<DiagnosisDto>> AnalyzeAsync([Body] DiagnosticRequestDto request);
    }
}