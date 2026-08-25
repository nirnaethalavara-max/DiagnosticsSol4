using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace Diagnostics.Infrastructure.Repositories
{
    public class SqlUserRepository : IUserRepository
    {
        private readonly DiagnosticsContext _context;

        public SqlUserRepository(DiagnosticsContext context)
        {
            _context = context;
        }

        public async Task<bool> ExistsAsync(string login)
        {
            return await _context.Users.AnyAsync(u => u.Login == login);
        }

        public void Add(User user)
        {
            _context.Users.Add(user);
        }

        public void Remove(User user)
        {
            _context.Users.Remove(user);
        }

        public async Task<User?> GetByLoginWithRoleAsync(string login)
        {
            return await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Login == login);
        }

    }

}
