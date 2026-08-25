using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.Json;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diagnostics.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Адміністратар")]
    public class AdminReferenceController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        // Бяспечны "белы спіс" даведнікаў
        private static readonly Dictionary<string, Type> AllowedEntities = new(StringComparer.OrdinalIgnoreCase)
        {
            { "Species", typeof(Species) },
            { "Test", typeof(Test) },
            { "Diagnosis", typeof(Diagnosis) },
            { "State", typeof(State) },
            { "TestInterpretation", typeof(TestInterpretation) },
            { "TestNorm", typeof(TestNorm) }
        };

        public AdminReferenceController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        
        // =========================================================================
        // АТРЫМАННЕ ЎСІХ ЗАПІСАЎ (GET api/AdminReference/{entityName})
        // =========================================================================
        [HttpGet("{entityName}")]
        public async Task<IActionResult> GetAll(string entityName)
        {
            try
            {
                if (!AllowedEntities.TryGetValue(entityName, out var type))
                    return BadRequest(new { message = $"Табліца '{entityName}' не падтрымліваецца." });

                var method = _unitOfWork.GetType().GetMethod(nameof(_unitOfWork.GetAllAsync))?.MakeGenericMethod(type);
                if (method == null) return StatusCode(500, "Тэхнічная памылка доступу да рэпазіторыя.");

                var task = (Task)method.Invoke(_unitOfWork, null)!;
                await task;

                var rawResult = ((dynamic)task).Result as System.Collections.IEnumerable;
                if (rawResult == null) return Ok(Array.Empty<object>());

                // 1. Вызначаем толькі рэальныя ўласцівасці мадэлі (адсякаем калекцыі-сувязі)
                var properties = type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                    .Where(p => p.PropertyType.IsPrimitive ||
                                p.PropertyType == typeof(string) ||
                                p.PropertyType == typeof(decimal) ||
                                p.PropertyType == typeof(double) ||
                                p.PropertyType == typeof(int) ||
                                p.PropertyType == typeof(long) ||
                                p.PropertyType.IsEnum ||
                                Nullable.GetUnderlyingType(p.PropertyType) != null)
                    .ToList();

                var cleanedList = new List<Dictionary<string, object?>>();

                foreach (var item in rawResult)
                {
                    var dict = new Dictionary<string, object?>();
                    foreach (var prop in properties)
                    {
                        dict[prop.Name] = prop.GetValue(item);
                    }
                    cleanedList.Add(dict);
                }

                // Каб System.Text.Json не змяняла арыгінальныя імёны на camelCase, 
                // вяртаем JSON у выглядзе кастомнага кантэнту з адключанай палітыкай наймення.
                var jsonOptions = new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNamingPolicy = null // Захоўваем Id, TestName, UnitOfMeasure як у C#
                };

                return Content(System.Text.Json.JsonSerializer.Serialize(cleanedList, jsonOptions), "application/json");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Памылка сервера: {ex.Message}" });
            }
        }


        // =========================================================================
        // СТВАРЭННЕ (POST api/AdminReference/{entityName})
        // =========================================================================
        [HttpPost("{entityName}")]
        public async Task<IActionResult> CreateEntity(string entityName, [FromBody] JsonElement jsonBody)
        {
            try
            {
                if (!AllowedEntities.TryGetValue(entityName, out var type))
                    return BadRequest(new { message = $"Табліца '{entityName}' не знойдзена." });

                object? entity = JsonSerializer.Deserialize(jsonBody.GetRawText(), type, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (entity == null)
                    return BadRequest(new { message = "Пустыя ці няправільныя дадзеныя." });

                // Выклікаем AddGenericAsync<T>()
                var method = _unitOfWork.GetType().GetMethod(nameof(_unitOfWork.AddGenericAsync))?.MakeGenericMethod(type);
                if (method == null) return StatusCode(500, "Тэхнічная памылка пры даданні.");

                await (Task)method.Invoke(_unitOfWork, new object[] { entity })!;
                await _unitOfWork.CompleteAsync();

                return StatusCode(201, new { message = $"Запіс дададзены ў '{entityName}'." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Памылка: {ex.InnerException?.Message ?? ex.Message}" });
            }
        }

        // =========================================================================
        // РЭДАГАВАННЕ (PUT api/AdminReference/{entityName})
        // =========================================================================
        [HttpPut("{entityName}")]
        public async Task<IActionResult> UpdateEntity(string entityName, [FromBody] JsonElement jsonBody)
        {
            try
            {
                if (!AllowedEntities.TryGetValue(entityName, out var type))
                    return BadRequest(new { message = $"Табліца '{entityName}' не знойдзена." });

                object? entity = JsonSerializer.Deserialize(jsonBody.GetRawText(), type, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (entity == null)
                    return BadRequest(new { message = "Няправільныя дадзеныя." });

                // Выклікаем UpdateGeneric<T>()
                var method = _unitOfWork.GetType().GetMethod(nameof(_unitOfWork.UpdateGeneric))?.MakeGenericMethod(type);
                if (method == null) return StatusCode(500, "Тэхнічная памылка пры абнаўленні.");

                method.Invoke(_unitOfWork, new object[] { entity });
                await _unitOfWork.CompleteAsync();

                return Ok(new { message = $"Запіс у '{entityName}' абноўлены." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Памылка: {ex.InnerException?.Message ?? ex.Message}" });
            }
        }

        // =========================================================================
        // ВЫДАЛЕННЕ ПА ID (DELETE api/AdminReference/{entityName}/{id})
        // =========================================================================
        [HttpDelete("{entityName}/{id}")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> DeleteEntity(string entityName, long id)
        {
            try
            {
                if (!AllowedEntities.TryGetValue(entityName, out var type))
                    return BadRequest(new { message = $"Табліца '{entityName}' не знойдзена." });

                var getMethod = _unitOfWork.GetType().GetMethod(nameof(_unitOfWork.GetByIdGenericAsync))?.MakeGenericMethod(type);
                if (getMethod == null) return StatusCode(500, "Тэхнічная памылка пошуку.");

                var getTask = (Task)getMethod.Invoke(_unitOfWork, new object[] { id })!;
                await getTask;
                // Замест асобнага await getTask і .Result робім так:
                var existingEntity = await (dynamic)getMethod.Invoke(_unitOfWork, new object[] { id })!;

                if (existingEntity == null)
                    return NotFound(new { message = $"Запіс з ID {id} у табліцы '{entityName}' не знойдзены." });


                if (existingEntity == null)
                    return NotFound(new { message = $"Запіс з ID {id} у табліцы '{entityName}' не знойдзены." });

                var removeMethod = _unitOfWork.GetType().GetMethod(nameof(_unitOfWork.RemoveGeneric))?.MakeGenericMethod(type);
                if (removeMethod == null) return StatusCode(500, "Тэхнічная памылка выдалення.");

                removeMethod.Invoke(_unitOfWork, new object[] { existingEntity });
                await _unitOfWork.CompleteAsync();

                return Ok(new { message = $"Запіс з ID {id} выдалены з '{entityName}'." });
            }
            catch (Exception ex)
            {
                var errorMsg = ex.InnerException?.Message ?? ex.Message;
                if (errorMsg.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new { message = "Немагчыма выдаліць запіс, бо ён выкарыстоўваецца ў іншых журналах або картах пацыентаў." });
                }
                return StatusCode(500, new { message = $"Памылка сервера: {errorMsg}" });
            }
        }
    }
}
