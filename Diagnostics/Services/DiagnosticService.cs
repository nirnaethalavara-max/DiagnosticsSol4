using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;

namespace Diagnostics.Services
{
    public class ServerDiagnosticService
    {
        private readonly TestEvaluationService _evaluationService;
        private readonly IUnitOfWork _unitOfWork;

        public ServerDiagnosticService(TestEvaluationService evaluationService, IUnitOfWork unitOfWork)
        {
            _evaluationService = evaluationService;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<Diagnosis>> GetDiagnosesForRequestAsync(DiagnosticRequestDto dto)
        {
            // 1. Спампоўваем усе аналізы гэтага пацыента праз Unit of Work
            var allRecords = (await _unitOfWork.TestResults.GetByCardNumberAsync(dto.CardNumber)).ToList();

            if (!allRecords.Any())
            {
                throw new InvalidOperationException($"У пацыента з карткай {dto.CardNumber} няма аналізаў для правядзення дыягностыкі.");
            }

            List<TestResult> recordsToAnalyze;

            if (dto.SelectedRecordIds != null && dto.SelectedRecordIds.Any())
            {
                recordsToAnalyze = allRecords
                    .Where(r => dto.SelectedRecordIds.Contains(r.Id))
                    .ToList();
            }
            else
            {
                var latestDate = allRecords
                    .Where(r => !string.IsNullOrEmpty(r.TestDate))
                    .Select(r => r.TestDate)
                    .OrderByDescending(d => d)
                    .FirstOrDefault();

                if (latestDate == null)
                {
                    recordsToAnalyze = allRecords;
                }
                else
                {
                    recordsToAnalyze = allRecords
                        .Where(r => r.TestDate == latestDate)
                        .ToList();
                }
            }

            if (!recordsToAnalyze.Any())
            {
                throw new InvalidOperationException("Не знойдзена аналізаў, якія адпавядаюць крытэрыям выбару.");
            }

            return await PerformDiagnosticsAsync(recordsToAnalyze);
        }

        public async Task<List<Diagnosis>> PerformDiagnosticsAsync(List<TestResult> results)
        {
            if (results == null || !results.Any()) return new List<Diagnosis>();

            IEqualityComparer<Diagnosis> idComparer = new DiagnosisIdComparer();
            var setsOfDiagnoses = new List<HashSet<Diagnosis>>();

            // Выклікаем метад, які цяпер зноў сам падцягвае дыягназы праз ThenInclude
            var deviations = await _evaluationService.GetDeviationsAsync(results);

            foreach (var (_, interpretation) in deviations)
            {
                var diagnoses = interpretation?.ResultingState?.Diagnoses;

                if (diagnoses != null && diagnoses.Any())
                {
                    setsOfDiagnoses.Add(new HashSet<Diagnosis>(diagnoses, idComparer));
                }
            }

            if (!setsOfDiagnoses.Any()) return new List<Diagnosis>();

            var intersection = new HashSet<Diagnosis>(setsOfDiagnoses.First(), idComparer);
            foreach (var set in setsOfDiagnoses.Skip(1))
            {
                intersection.IntersectWith(set);
            }

            return intersection.Any()
                ? intersection.ToList()
                : setsOfDiagnoses.SelectMany(x => x).DistinctBy(d => d.Id).ToList();
        }
    }

    public class DiagnosisIdComparer : IEqualityComparer<Diagnosis>
    {
        public bool Equals(Diagnosis? x, Diagnosis? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null) return false;
            return x.Id == y.Id;
        }

        public int GetHashCode(Diagnosis obj)
        {
            return obj.Id.GetHashCode();
        }
    }
}
