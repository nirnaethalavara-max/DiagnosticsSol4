using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Refit;

namespace ClientDiagnostics.Services
{
    // Гэты інтэрфейс аўтаматычна генеруе HTTP-запыты да нашага сервернага кантролера
    public interface IAdminReferenceApi
    {
        [Get("/api/AdminReference/{entityName}")]
        Task<List<T>> GetAllAsync<T>(string entityName) where T : class;

        [Post("/api/AdminReference/{entityName}")]
        Task CreateAsync(string entityName, [Body] object entity);

        [Put("/api/AdminReference/{entityName}")]
        Task UpdateAsync(string entityName, [Body] object entity);

        // Выкарыстоўваем параметр з зоркачкай, каб перадаць увесь хвост адрасу цалкам
        [Delete("/api/AdminReference/{*path}")]
        Task DeleteAsync(string path);




        [Get("/api/AdminReference/{entityName}")]
        Task<List<Dictionary<string, object>>> GetDynamicAllAsync(string entityName);
    }
}
