using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Diagnostics.Services;
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diagnostics.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DiagnosticController : ControllerBase
    {
        private readonly ServerDiagnosticService _diagnosticService;       
        public DiagnosticController(ServerDiagnosticService diagnosticService)
        {
            _diagnosticService = diagnosticService;
        }

        [HttpPost("analyze")]
        public async Task<IActionResult> Analyze([FromBody] DiagnosticRequestDto dto)
        {
            try
            {
                // 1. Валідацыя структуры запыту
                if (dto == null || string.IsNullOrWhiteSpace(dto.CardNumber))
                {
                    return BadRequest(new { message = "Няправільны або пусты нумар карткі пацыента." });
                }

                // 2. Выклікаем сэрвіс
                List<Diagnosis> diagnoses = await _diagnosticService.GetDiagnosesForRequestAsync(dto);

                // 3. Фарматуем чысты JSON без цыклічных спасылак для WPF
                var resultDto = diagnoses.Select(d => new
                {
                    d.Id,
                    d.Name
                }).ToList();

                return Ok(resultDto);
            }
            catch (InvalidOperationException ex) // Перахопліваем нашы памылкі валідацыі аналізаў (400)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Памылка сервера пры правядзенні дыягностыкі: {ex.Message}");
            }
        }
    }
}
