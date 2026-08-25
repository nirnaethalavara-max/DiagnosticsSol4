using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Shared.Dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diagnostics.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    // Абмяжоўваем доступ: звычайныя лекары праглядаць логі маніпуляцый не маюць права
    [Authorize(Roles = "Галоўны ўрач,Адміністратар")]
    public class ManagementController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public ManagementController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // =====================================================
        // ПРАГЛЯД ЖУРНАЛА АЎДЫТУ ЗМЯНЕННЯЎ (GET api/Management/logs)
        // =====================================================
        [HttpGet("logs")]
        public async Task<IActionResult> GetAuditLogs()
        {
            try
            {
                var logs = await _unitOfWork.AuditLogs.GetAllWithDetailsAsync();

                // Простая праекцыя ў наш новы DTO. Логіка дэкадавання схаваная ўнутры класа!
                var resultDto = logs.Select(l => new AuditLogDto
                {
                    Id = l.Id,
                    UserId = l.UserId,
                    DoctorName = l.User != null && !string.IsNullOrEmpty(l.User.FullName)
                        ? l.User.FullName
                        : "Выдалены карыстальнік",
                    ActionType = l.ActionType,
                    TableName = l.TableName,
                    RecordId = l.RecordId,
                    OldValue = l.OldValue, // тут аўтаматычна спрацуе Regex.Unescape
                    NewValue = l.NewValue,
                    ChangeDate = l.ChangeDate
                }).ToList();

                return Ok(resultDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Памылка сервера пры загрузцы часопіса аўдыту: {ex.Message}");
            }
        }

    }
}
