using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Services; // Падключаем прастору імёнаў вашага новага сэрвісу
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace Diagnostics.Infrastructure.Repositories
{
    public class SqlTestResultRepository : ITestResultRepository
    {
        private readonly DiagnosticsContext _context;
        // 1. Дадаем поле для нашага новага сэрвісу ацэнкі
        private readonly TestEvaluationService _evaluationService;

        // 2. Прымаем сэрвіс праз канструктар разам з кантэкстам БД
        public SqlTestResultRepository(DiagnosticsContext context, TestEvaluationService evaluationService)
        {
            _context = context;
            _evaluationService = evaluationService;
        }

        // СТАРАГА ПРЫВАТНАГА МЕТАДУ БОЛЬШ НАМА — ён цалкам выдалены!

        public async Task<IEnumerable<TestResult>> GetByCardNumberAsync(string cardNumber)
        {
            // 1. Атрымліваем усе аналізы пацыента адным запытам
            var records = await _context.TestResults
                .Include(r => r.Test)
                .Include(r => r.Species)
                .Where(r => r.CardNumber == cardNumber)
                .ToListAsync();

            // 2. ВЫКЛІКАЕМ СЭРВІС: Ён аўтаматычна і вельмі хутка ацэніць увесь спіс
            // Замест N+1 запытаў выконваецца ўсяго 2 пакетныя запыты
            await _evaluationService.EvaluateBatchAsync(records);

            return records;
        }

        // 1. АБНАЎЛЯЕМ МЕТАД ДЛЯ ТАБЛІЦЫ (Дадаем дату апошняга тэсту)
        public async Task<IEnumerable<PatientLookupDto>> GetUniquePatientsAsync()
        {
            // 1. Спачатку выконваем запыт і групуем тэкставыя дадзеныя на баку БД
            var rawData = await _context.TestResults
                .Include(r => r.Species)
                .GroupBy(r => new { r.CardNumber, r.PatientName, SpeciesName = r.Species.Name })
                .Select(g => new
                {
                    g.Key.CardNumber,
                    g.Key.PatientName,
                    g.Key.SpeciesName,
                    // Шукаем максімальную дату як РАДОК. SQLite гэта цудоўна разумее!
                    MaxDateString = g.Max(r => r.TestDate)
                })
                .ToListAsync(); // Запыт сышоў на сервер і вярнуўся ў памяць (In-Memory)

            // 2. Цяпер у памяці бяспечна мапім у DTO і канвертуем радок у DateTime?
            return rawData.Select(d => new PatientLookupDto
            {
                CardNumber = d.CardNumber,
                PatientName = d.PatientName,
                SpeciesName = d.SpeciesName,
                // Сюды прыйдзе рэальны DateTime або null, калі даты не было
                TestDate = !string.IsNullOrEmpty(d.MaxDateString)
                    ? DateTime.Parse(d.MaxDateString)
                    : null
            }).ToList();
        }


        // 2. ДАДАЕМ НОВЫ МЕТАД ДЛЯ ГРАФІКА АДМІНІСТРАТАРА
        public async Task<IEnumerable<PatientLookupDto>> GetVisitsForLastMonthAsync(string fromDateIso)
        {
            // SQLite працуе з датамі як з радкамі. Параўнаньне string.Compare працуе ідэальна,
            // калі фармат даты ў БД — "yyyy-MM-dd" (напрыклад, "2026-06-22")
            return await _context.TestResults
                .Where(r => r.TestDate != null && string.Compare(r.TestDate, fromDateIso) >= 0)
                .Select(r => new PatientLookupDto
                {
                    CardNumber = r.CardNumber,
                    // Сюды імя і від жывёлы не патрэбны, бо для графіка трэба толькі КАРТКА + ДАТА
                    PatientName = string.Empty,
                    SpeciesName = string.Empty,
                    TestDate = Convert.ToDateTime(r.TestDate)
                })
                .ToListAsync();
        }


        public void RemoveRange(IEnumerable<TestResult> entities)
        {
            _context.TestResults.RemoveRange(entities);
        }

        public async Task<TestResult?> GetByIdAsync(long id)
        {
            return await _context.TestResults.FindAsync(id);
        }

        public async Task AddAsync(TestResult entity)
        {
            await _context.TestResults.AddAsync(entity);
        }
    }
}
