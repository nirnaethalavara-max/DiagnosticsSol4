using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Diagnostics.Shared.Models;

public class TestEvaluationService
{
    private readonly DiagnosticsContext _context;

    public TestEvaluationService(DiagnosticsContext context)
    {
        _context = context;
    }

    /// <summary>
    /// АПТЫМІЗАВАНА: Ацэньвае спіс вынікаў (Вызначае станы: Гіпаглікемія і г.д.)
    /// </summary>
    public async Task EvaluateBatchAsync(IEnumerable<TestResult> results)
    {
        if (results == null || !results.Any()) return;

        var testIds = results.Select(r => r.TestId).Distinct().ToList();
        var speciesIds = results.Select(r => r.SpeciesId).Distinct().ToList();

        var norms = await _context.TestNorms
            .AsNoTracking()
            .Where(n => testIds.Contains(n.TestId) && speciesIds.Contains(n.SpeciesId))
            .ToListAsync();

        var normsLookup = norms
            .GroupBy(n => (n.TestId, n.SpeciesId))
            .ToDictionary(g => g.Key, g => g.First());

        // ЗМЕНЕНА: робім спіс з long?, каб пазбегнуць падзення на Nullable-полях
        var normIds = norms.Select(n => (long?)n.Id).ToList();

        var interpretations = await _context.TestInterpretations
            .AsNoTracking()
            .Include(ti => ti.ResultingState)
            // ЗМЕНЕНА: прыбраны небяспечны кастынг (long)
            .Where(ti => testIds.Contains(ti.TestId) && normIds.Contains(ti.NormId))
            .ToListAsync();

        foreach (var r in results)
        {
            var key = (r.TestId, r.SpeciesId);
            if (!normsLookup.TryGetValue(key, out var baseNorm))
            {
                r.ConditionName = "Няма нормы";
                r.StatusId = 3;
                continue;
            }

            if (r.ResultValue >= baseNorm.NormMin && r.ResultValue <= baseNorm.NormMax)
            {
                r.ConditionName = "Норма";
                r.StatusId = 0;
                continue;
            }

            bool isHigher = r.ResultValue > baseNorm.NormMax;
            r.StatusId = isHigher ? 1 : 2;

            string targetText = isHigher ? "Падвышаны" : "Паніжаны";

            var interp = interpretations.FirstOrDefault(ti =>
                ti.TestId == r.TestId &&
                ti.NormId == baseNorm.Id &&
                ti.InterpretationName == targetText);

            r.ConditionName = interp?.ResultingState?.Name ?? targetText;
        }
    }

    /// <summary>
    /// АПТЫМІЗАВАНА: Вяртае толькі адхіленні ад нормы і адразу падцягвае дыягназы
    /// </summary>
    public async Task<List<(TestResult Result, TestInterpretation Interpretation)>> GetDeviationsAsync(List<TestResult> results)
    {
        var deviations = new List<(TestResult Result, TestInterpretation Interpretation)>();
        if (results == null || !results.Any()) return deviations;

        var testIds = results.Select(r => r.TestId).Distinct().ToList();
        var speciesIds = results.Select(r => r.SpeciesId).Distinct().ToList();

        var allNorms = await _context.TestNorms
            .AsNoTracking()
            .Where(n => testIds.Contains(n.TestId) && speciesIds.Contains(n.SpeciesId))
            .ToListAsync();

        var normsLookup = allNorms
            .GroupBy(n => (n.TestId, n.SpeciesId))
            .ToDictionary(g => g.Key, g => g.First());

        // ЗМЕНЕНА: робім спіс з long?, каб пазбегнуць падзення на Nullable-полях
        var normIds = allNorms.Select(n => (long?)n.Id).ToList();

        // Загружаем інтэрпрэтацыі, стан і калекцыю звязаных дыягназаў 
        var allInterpretations = await _context.TestInterpretations
            .AsNoTracking()
            .Include(ti => ti.ResultingState)
                .ThenInclude(rs => rs.Diagnoses)
            // ЗМЕНЕНА: прыбраны небяспечны кастынг (long)
            .Where(ti => testIds.Contains(ti.TestId) && normIds.Contains(ti.NormId))
            .ToListAsync();

        foreach (var res in results)
        {
            var key = (res.TestId, res.SpeciesId);
            if (!normsLookup.TryGetValue(key, out var baseNorm)) continue;

            if (res.ResultValue >= baseNorm.NormMin && res.ResultValue <= baseNorm.NormMax)
                continue;

            bool isHigher = res.ResultValue > baseNorm.NormMax;
            string targetText = isHigher ? "Падвышаны" : "Паніжаны";

            TestInterpretation? interpretation = allInterpretations.FirstOrDefault(ti =>
                ti.TestId == res.TestId &&
                ti.NormId == baseNorm.Id &&
                ti.InterpretationName == targetText);

            if (interpretation != null)
            {
                deviations.Add((res, interpretation));
            }
        }

        return deviations;
    }
}
