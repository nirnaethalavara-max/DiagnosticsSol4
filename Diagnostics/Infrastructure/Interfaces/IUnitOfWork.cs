using Diagnostics.Shared.Models;

namespace Diagnostics.Infrastructure.Interfaces
{
    public interface IUnitOfWork
    {
        IUserRepository Users { get; }
        ITestResultRepository TestResults { get; }
        Task<int> CompleteAsync();
        IAuditLogRepository AuditLogs { get; }
        Task<IEnumerable<Species>> GetAllSpeciesAsync();
        Task<IEnumerable<Test>> GetAllAvailableTestsAsync();
        Task AddGenericAsync<T>(T entity) where T : class; 
        void UpdateGeneric<T>(T entity) where T : class;
        void RemoveGeneric<T>(T entity) where T : class;
        Task<IEnumerable<T>> GetAllAsync<T>() where T : class;
        Task<T?> GetByIdGenericAsync<T>(long id) where T : class;


    }
}
