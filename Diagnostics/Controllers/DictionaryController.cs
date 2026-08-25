using Diagnostics.Infrastructure.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Diagnostics.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // Даступна ўсім аўтарызаваным урачам па токенах
    public class DictionaryController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public DictionaryController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // =====================================================
        // 1. АТРЫМАННЕ ЎСІХ ВІДАЎ ЖЫВЁЛ (GET api/Dictionary/species)
        // =====================================================
        [HttpGet("species")]
        public async Task<IActionResult> GetSpecies()
        {
            try
            {
                // Выклікаем метад з Unit of Work
                var speciesList = await _unitOfWork.GetAllSpeciesAsync();

                // Абразаем магчымыя цыклічныя спасылкі, пакідаючы лёгкі JSON для ComboBox
                var result = speciesList.Select(s => new
                {
                    s.Id,
                    s.Name
                }).ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Памылка сервера пры загрузцы відаў жывёл: {ex.Message}");
            }
        }

        // =====================================================
        // 2. АТРЫМАННЕ ЎСІХ ДАСТУПНЫХ ТЭСТАЎ (GET api/Dictionary/tests)
        // =====================================================
        [HttpGet("tests")]
        public async Task<IActionResult> GetAvailableTests()
        {
            try
            {
                var testsList = await _unitOfWork.GetAllAvailableTestsAsync();

                // Перадаем ID, назву тэсту і адзінкі вымярэння для вашай WPF-формы
                var result = testsList.Select(t => new
                {
                    t.Id,
                    t.TestName,
                    t.UnitOfMeasure // Каб у табліцы WPF прыгожа падстаўлялася "ммоль/л" ці "г/л"
                }).ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Памылка сервера пры загрузцы лабараторных тэстаў: {ex.Message}");
            }
        }
    }
}
