using Refit;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace ClientDiagnostics.Infrastructure
{
    public interface IAdminReferenceApi
    {
        [Get("/api/AdminReference/{entityName}")]
        Task<List<JsonElement>> GetAllAsync(string entityName);

        [Post("/api/AdminReference/{entityName}")]
        Task<HttpResponseMessage> CreateAsync(string entityName, [Body] object entity);

        [Put("/api/AdminReference/{entityName}")]
        Task<HttpResponseMessage> UpdateAsync(string entityName, [Body] object entity);

        [Delete("/api/AdminReference/{entityName}/{id}")]
        Task DeleteAsync(string entityName, string id); // <--- Замянілі Task<HttpResponseMessage> на Task



    }
}