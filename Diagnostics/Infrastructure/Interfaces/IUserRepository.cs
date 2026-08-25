using Diagnostics.Shared.Models;

namespace Diagnostics.Infrastructure.Interfaces
{
    public interface IUserRepository
    {
        Task<bool> ExistsAsync(string login);

        void Add(User user);
        void Remove(User user);
        Task<User?> GetByLoginWithRoleAsync(string login);
    }
}
