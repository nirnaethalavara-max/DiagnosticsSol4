using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Services; // Падключаем новы сэрвіс
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diagnostics.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PatientsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly PatientManagementService _patientService; // Наш адзіны памочнік для запісу/зменаў

        public PatientsController(IUnitOfWork unitOfWork, PatientManagementService patientService)
        {
            _unitOfWork = unitOfWork;
            _patientService = patientService;
        }

        [HttpGet("lookup")]
        [Authorize]
        public async Task<IActionResult> GetPatientsLookup()
        {
            try
            {
                var uniquePatients = await _unitOfWork.TestResults.GetUniquePatientsAsync();
                return Ok(uniquePatients);
            }
            catch (Exception ex) { return StatusCode(500, $"Памылка сервера пры хуткім пошуку: {ex.Message}"); }
        }

        [HttpGet("history/{cardNumber}")]
        [Authorize]
        public async Task<IActionResult> GetHistory(string cardNumber)
        {
            try
            {
                // Атрымліваем поўныя запісы (ужо з ацэнкай)
                var history = await _unitOfWork.TestResults.GetByCardNumberAsync(cardNumber);

                // Праекцыя ў DTO з даданнем палёў з навігацыйных уласцівасцей
                var resultDto = history.Select(r => new TestResultDto
                {
                    Id = r.Id,
                    TestId = r.TestId,
                    TestName = r.Test?.TestName ?? "Невядомы тэст",
                    UnitOfMeasure = r.Test?.UnitOfMeasure ?? string.Empty,
                    ResultValue = r.ResultValue,
                    TestDate = r.TestDate,
                    ConditionName = r.ConditionName ?? "Не вызначана",
                    StatusId = r.StatusId
                });

                return Ok(resultDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Памылка сервера пры загрузцы гісторыі: {ex.Message}");
            }
        }

        [HttpDelete("{cardNumber}")]
        [Authorize(Roles = "Галоўны ўрач,Адміністратар")]
        public async Task<IActionResult> Delete(string cardNumber)
        {
            try
            {
                var records = await _unitOfWork.TestResults.GetByCardNumberAsync(cardNumber);
                if (records == null || !records.Any()) return NotFound(new { message = "Пацыент не знойдзены." });

                _unitOfWork.TestResults.RemoveRange(records);
                await _unitOfWork.CompleteAsync();
                return Ok(new { message = "Пацыент і ўсе яго аналізы паспяхова выдалены." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Памылка базы дадзеных SQLite!", details = ex.InnerException?.Message ?? ex.Message });
            }
        }

        [HttpDelete("record/{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteSingleRecord(long id)
        {
            try
            {
                var record = await _unitOfWork.TestResults.GetByIdAsync(id);
                if (record == null) return NotFound(new { message = "Аналіз не знойдзены." });

                _unitOfWork.TestResults.RemoveRange(new List<TestResult> { record });
                await _unitOfWork.CompleteAsync();
                return Ok(new { message = "Запіс аналізу паспяхова выдалены." });
            }
            catch (Exception ex) { return StatusCode(500, $"Памылка сервера пры выдаленні запісу: {ex.Message}"); }
        }

        // =========================================================================
        // ТОНКІ МЕТАД СТВАРЭННЯ
        // =========================================================================
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreatePatient([FromBody] CreatePatientWithTestsDto dto)
        {
            try
            {
                if (dto == null || string.IsNullOrWhiteSpace(dto.CardNumber))
                    return BadRequest(new { message = "Няправільныя або пустыя дадзеныя карткі." });

                var tokenUserId = User.FindFirst("id")?.Value;
                if (string.IsNullOrEmpty(tokenUserId))
                    return Unauthorized(new { message = "Карыстальнік не аўтэнтыфікаваны." });

                long doctorId = long.Parse(tokenUserId);

                // Выклікаем метад сэрвісу бізнес-логікі
                await _patientService.CreatePatientAsync(dto, doctorId);

                return StatusCode(201, new { message = "Картка пацыента паспяхова захавана." });
            }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
            catch (Exception ex) { return StatusCode(500, $"Памылка сервера пры захаванні: {ex.Message}"); }
        }

        // =========================================================================
        // ТОНКІ МЕТАД РЭДАГАВАННЕ
        // =========================================================================
        [HttpPut("{cardNumber}")]
        [Authorize]
        public async Task<IActionResult> UpdatePatient(string cardNumber, [FromBody] PatientUpdateDto model)
        {
            try
            {
                if (model == null) return BadRequest(new { message = "Дадзеныя запыту пустыя." });

                // Выклікаем метад сэрвісу бізнес-логікі
                await _patientService.UpdatePatientAsync(cardNumber, model);

                return Ok(new { message = "Дадзеныя пацыента і аналізаў паспяхова перазапісаны." });
            }
            catch (InvalidOperationException ex) { return NotFound(new { message = ex.Message }); }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Памылка сервера пры захаванні рэдагавання!", details = ex.InnerException?.Message ?? ex.Message });
            }
        }

        [HttpGet("admin-stats")]
        [Authorize(Roles = "Галоўны ўрач,Адміністратар")] // Строгая праверка ролі на серверы
        public async Task<IActionResult> GetAdminStats()
        {
            try
            {
                // Вылічваем дату роўна месяц таму ў фармаце ISO для SQLite (yyyy-MM-dd)
                string oneMonthAgoIso = DateTime.Today.AddMonths(-1).ToString("yyyy-MM-dd");

                // Выклікаем наш новы метад праз UnitOfWork / Рэпазіторый
                var visits = await _unitOfWork.TestResults.GetVisitsForLastMonthAsync(oneMonthAgoIso);

                return Ok(visits);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Памылка сервера пры фарміраванні графіка: {ex.Message}");
            }
        }

        [HttpGet("exists/{cardNumber}")]
        [Authorize]
        public async Task<IActionResult> CheckCardNumberExists(string cardNumber)
        {
            try
            {
                // Шукаем запісы па нумары карткі ў рэпазіторыі
                var records = await _unitOfWork.TestResults.GetByCardNumberAsync(cardNumber);

                // Калі спіс не пусты — значыць, нумар ужо заняты
                bool exists = records != null && records.Any();

                return Ok(exists); // Вяртае true або false
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Памылка сервера пры праверцы нумара: {ex.Message}");
            }
        }

        [HttpGet("{cardNumber}/full")]
        [Authorize]
        public async Task<IActionResult> GetPatientFull(string cardNumber)
        {
            try
            {
                // Шукаем апошні запіс пацыента
                var records = await _unitOfWork.TestResults
                    .GetByCardNumberAsync(cardNumber);

                if (records == null || !records.Any())
                    return NotFound(new { message = "Пацыент не знойдзены" });

                // Бярэм першы (ці апошні) запіс для атрымання даных
                var latest = records.OrderByDescending(r => r.TestDate).First();

                // Загружаем від жывёлы (ужо ёсць у запісе праз навігацыйную ўласцівасць)
                var species = await _unitOfWork.GetAllSpeciesAsync(); // альбо проста latest.Species?.Name

                var result = new PatientFullDto
                {
                    CardNumber = latest.CardNumber,
                    PatientName = latest.PatientName,
                    SpeciesId = latest.SpeciesId,
                    SpeciesName = latest.Species?.Name ?? "Невядомы",
                    Age = latest.Age,
                    Gender = latest.Gender ?? string.Empty,
                    Anamnesis = latest.Anamnesis ?? string.Empty,
                    TestDate = !string.IsNullOrEmpty(latest.TestDate)
                        ? DateTime.Parse(latest.TestDate)
                        : null
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Памылка сервера: {ex.Message}" });
            }
        }

    }
}
