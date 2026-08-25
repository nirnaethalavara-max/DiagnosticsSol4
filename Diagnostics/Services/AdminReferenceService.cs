using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace ClientDiagnostics.Services
{
    public class AdminReferenceService
    {
        private readonly IAdminReferenceApi _api;

        // Канструктар прымае гатовы API-кліент, зарэгістраваны ў DI-кантэйнеры
        public AdminReferenceService(IAdminReferenceApi api)
        {
            _api = api;
        }

        // Гэты метад выклікаецца рэфлексіяй з нашай AdminViewModel
        public async Task<List<T>> GetAllAsync<T>(string entityName) where T : class
        {
            return await _api.GetAllAsync<T>(entityName);
        }

        public async Task CreateAsync(string entityName, object entity)
        {
            await _api.CreateAsync(entityName, entity);
        }

        public async Task UpdateAsync(string entityName, object entity)
        {
            await _api.UpdateAsync(entityName, entity);
        }

        public async Task DeleteAsync(string entityName, long id)
        {
            string path = $"{entityName}/{id}";

            // ВРЕМЕННЫ ТЭСТ: пакажа, які шлях рэальна збіраецца ўнутры сэрвісу
            System.Windows.MessageBox.Show($"Сэрвіс атрымаў шлях: {path}", "Тэст Сэрвісу");

            await _api.DeleteAsync(path);
        }




        public async Task<List<Dictionary<string, object>>> GetDynamicAllAsync(string entityName)
        {
            return await _api.GetDynamicAllAsync(entityName);
        }
    }
}
