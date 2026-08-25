using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using ClientDiagnostics.Infrastructure;
using Refit;

namespace ClientDiagnostics.Services
{
    public class AdminReferenceService
    {
        private readonly IAdminReferenceApi _api;

        public AdminReferenceService(IAdminReferenceApi api)
        {
            _api = api;
        }

        public async Task<List<T>> GetAllAsync<T>(string entityName) where T : class, new()
        {
            try
            {
                var elements = await _api.GetAllAsync(entityName);
                var result = new List<T>();
                foreach (var element in elements)
                {
                    var obj = JsonSerializer.Deserialize<T>(element.GetRawText());
                    if (obj != null) result.Add(obj);
                }
                return result;
            }
            catch (Exception ex)
            {
                throw new Exception($"Памылка загрузкі {entityName}: {ex.Message}");
            }
        }

        public async Task CreateAsync(string entityName, object entity)
        {
            try
            {
                var response = await _api.CreateAsync(entityName, entity);
                response.EnsureSuccessStatusCode();
            }
            catch (ApiException ex)
            {
                throw new Exception($"Памылка стварэння: {ex.Message}");
            }
        }

        public async Task UpdateAsync(string entityName, object entity)
        {
            try
            {
                var response = await _api.UpdateAsync(entityName, entity);
                response.EnsureSuccessStatusCode();
            }
            catch (ApiException ex)
            {
                throw new Exception($"Памылка абнаўлення: {ex.Message}");
            }
        }

        public async Task DeleteAsync(string entityName, long id)
        {
            // Проста чакаем выканання. Калі будзе памылка сервера, Refit сам выкіне Exception
            await _api.DeleteAsync(entityName, id.ToString());
        }




    }
}