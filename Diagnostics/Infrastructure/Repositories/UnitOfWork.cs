using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Services;
using Diagnostics.Shared.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using System.Text.Encodings.Web;

namespace Diagnostics.Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly DiagnosticsContext _context;

        public IUserRepository Users { get; private set; }
        public ITestResultRepository TestResults { get; private set; }
        public IAuditLogRepository AuditLogs { get; private set; }
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UnitOfWork(
            DiagnosticsContext context,
            TestEvaluationService evaluationService,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;

            Users = new SqlUserRepository(_context);
            TestResults = new SqlTestResultRepository(_context, evaluationService);
            AuditLogs = new SqlAuditLogRepository(_context);
        }

        // =========================================================================
        // ВЫПРАЎЛЕНА: Аўтаматычны перахоп змяненняў і запіс гісторыі «да/пасля»
        // =========================================================================
        public async Task<int> CompleteAsync()
        {
            // 1. Збіраем аўдыт-лагі ПЕРАД захаваннем, пакуль EF Core памятае старыя значэнні
            var auditEntries = OnBeforeSaveChanges();

            // 2. Захоўваем асноўныя дадзеныя (гэта згенеруе ID для новых запісаў)
            var result = await _context.SaveChangesAsync();

            // 3. Калі ёсць лагі, запісваем іх (актуальна для захавання ID новых аб'ектаў)
            if (auditEntries.Any())
            {
                await _context.Set<AuditLog>().AddRangeAsync(auditEntries);
                await _context.SaveChangesAsync(); // Захоўваем ужо самі лагі
            }

            return result;
        }

        private List<AuditLog> OnBeforeSaveChanges()
        {
            _context.ChangeTracker.DetectChanges();
            var auditEntries = new List<AuditLog>();

            // Правяраем, ці ёсць аўтэнтыфікаваны карыстальнік
            var userIdClaim = _httpContextAccessor.HttpContext?.User?.FindFirst("id");
            if (userIdClaim == null || !long.TryParse(userIdClaim.Value, out long currentUserId))
            {
                // Калі карыстальнік не аўтэнтыфікаваны - не ствараем лагі
                return auditEntries;
            }
            var serializeOptions = new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };


            foreach (var entry in _context.ChangeTracker.Entries())
            {
                // Прапускаем AuditLog і незмененыя запісы
                if (entry.Entity is AuditLog || entry.State == EntityState.Detached || entry.State == EntityState.Unchanged)
                    continue;

                // Ствараем адзін аб'ект лога
                var log = new AuditLog
                {
                    TableName = entry.Entity.GetType().Name,
                    ActionType = entry.State.ToString(),
                    ChangeDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    UserId = currentUserId
                };

                var oldValues = new Dictionary<string, object?>();
                var newValues = new Dictionary<string, object?>();

                // Збіраем змененыя ўласцівасці
                foreach (var property in entry.Properties)
                {
                    string propertyName = property.Metadata.Name;

                    // Апрацоўка першаснага ключа
                    if (property.Metadata.IsPrimaryKey())
                    {
                        if (entry.State != EntityState.Added && property.CurrentValue != null)
                        {
                            if (long.TryParse(property.CurrentValue.ToString(), out long id))
                            {
                                log.RecordId = id;
                            }
                        }
                        continue;
                    }

                    // Прапускаем канфідэнцыйныя даныя
                    if (propertyName == "PasswordHash")
                        continue;

                    switch (entry.State)
                    {
                        case EntityState.Added:
                            newValues[propertyName] = property.CurrentValue;
                            break;

                        case EntityState.Deleted:
                            oldValues[propertyName] = property.OriginalValue;
                            break;

                        case EntityState.Modified:
                            if (property.IsModified)
                            {
                                oldValues[propertyName] = property.OriginalValue;
                                newValues[propertyName] = property.CurrentValue;
                            }
                            break;
                    }
                }

                log.OldValue = oldValues.Any() ? JsonSerializer.Serialize(oldValues, serializeOptions) : null;
                log.NewValue = newValues.Any() ? JsonSerializer.Serialize(newValues, serializeOptions) : null;


                auditEntries.Add(log);
            }

            return auditEntries;
        }

        public async Task<IEnumerable<Species>> GetAllSpeciesAsync()
        {
            return await _context.Set<Species>().AsNoTracking().ToListAsync();
        }

        public async Task<IEnumerable<Test>> GetAllAvailableTestsAsync()
        {
            return await _context.Set<Test>().AsNoTracking().ToListAsync();
        }

        public async Task AddGenericAsync<T>(T entity) where T : class
        {
            await _context.Set<T>().AddAsync(entity);
        }

        public void UpdateGeneric<T>(T entity) where T : class
        {
            _context.Set<T>().Attach(entity);
            _context.Entry(entity).State = EntityState.Modified;
        }

        public void RemoveGeneric<T>(T entity) where T : class
        {
            _context.Set<T>().Remove(entity);
        }

        public void Dispose()
        {
            _context.Dispose();
        }
        public async Task<IEnumerable<T>> GetAllAsync<T>() where T : class
        {
            return await _context.Set<T>().AsNoTracking().ToListAsync();
        }

        public async Task<T?> GetByIdGenericAsync<T>(long id) where T : class
        {
            return await _context.Set<T>().FindAsync(id);
        }
    }
}