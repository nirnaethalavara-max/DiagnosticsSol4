using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Diagnostics.Shared.Models
{
    public partial class DiagnosticsContext : DbContext
    {
        public DiagnosticsContext()
        {
        }

        public DiagnosticsContext(DbContextOptions<DiagnosticsContext> options)
            : base(options)
        {
        }

        public virtual DbSet<AuditLog> AuditLogs { get; set; } = null!;
        public virtual DbSet<Diagnosis> Diagnoses { get; set; } = null!;
        public virtual DbSet<Role> Roles { get; set; } = null!;
        public virtual DbSet<Species> Species { get; set; } = null!;
        public virtual DbSet<State> States { get; set; } = null!;
        public virtual DbSet<Test> Tests { get; set; } = null!;
        public virtual DbSet<TestInterpretation> TestInterpretations { get; set; } = null!;
        public virtual DbSet<TestNorm> TestNorms { get; set; } = null!;
        public virtual DbSet<TestResult> TestResults { get; set; } = null!;
        public virtual DbSet<User> Users { get; set; } = null!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see http://go.microsoft.com/fwlink/?LinkId=723263.
                optionsBuilder.UseSqlite("Data Source=Diagnostics.db");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.ToTable("audit_logs");

                entity.Property(e => e.Id).HasColumnName("id");

                entity.Property(e => e.ActionType).HasColumnName("action_type");

                entity.Property(e => e.ChangeDate).HasColumnName("change_date");

                entity.Property(e => e.NewValue).HasColumnName("new_value");

                entity.Property(e => e.OldValue).HasColumnName("old_value");

                entity.Property(e => e.RecordId).HasColumnName("record_id");

                entity.Property(e => e.TableName).HasColumnName("table_name");

                entity.Property(e => e.UserId).HasColumnName("user_id");

                entity.HasOne(d => d.User)
                    .WithMany(p => p.AuditLogs)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.ClientSetNull);
            });

            modelBuilder.Entity<Diagnosis>(entity =>
            {
                entity.ToTable("diagnoses");

                entity.HasIndex(e => e.Name, "IX_diagnoses_name")
                    .IsUnique();

                entity.Property(e => e.Id).HasColumnName("id");

                entity.Property(e => e.Name).HasColumnName("name");

                entity.HasMany(d => d.Tests)
                    .WithMany(p => p.Diagnoses)
                    .UsingEntity<Dictionary<string, object>>(
                        "DiagnosisTest",
                        l => l.HasOne<Test>().WithMany().HasForeignKey("TestId"),
                        r => r.HasOne<Diagnosis>().WithMany().HasForeignKey("DiagnosisId"),
                        j =>
                        {
                            j.HasKey("DiagnosisId", "TestId");

                            j.ToTable("diagnosis_tests");

                            j.IndexerProperty<long>("DiagnosisId").HasColumnName("diagnosis_id");

                            j.IndexerProperty<long>("TestId").HasColumnName("test_id");
                        });
            });

            modelBuilder.Entity<Role>(entity =>
            {
                entity.ToTable("roles");

                entity.HasIndex(e => e.Name, "IX_roles_name")
                    .IsUnique();

                entity.Property(e => e.Id).HasColumnName("id");

                entity.Property(e => e.Name).HasColumnName("name");
            });

            modelBuilder.Entity<Species>(entity =>
            {
                entity.ToTable("species");

                entity.HasIndex(e => e.Name, "IX_species_name")
                    .IsUnique();

                entity.Property(e => e.Id).HasColumnName("id");

                entity.Property(e => e.Name).HasColumnName("name");
            });

            modelBuilder.Entity<State>(entity =>
            {
                entity.ToTable("states");

                entity.HasIndex(e => e.Name, "IX_states_name")
                    .IsUnique();

                entity.Property(e => e.Id).HasColumnName("id");

                entity.Property(e => e.Name).HasColumnName("name");

                entity.HasMany(d => d.Diagnoses)
                    .WithMany(p => p.States)
                    .UsingEntity<Dictionary<string, object>>(
                        "StateDiagnosis",
                        l => l.HasOne<Diagnosis>().WithMany().HasForeignKey("DiagnosisId"),
                        r => r.HasOne<State>().WithMany().HasForeignKey("StateId"),
                        j =>
                        {
                            j.HasKey("StateId", "DiagnosisId");

                            j.ToTable("state_diagnoses");

                            j.IndexerProperty<long>("StateId").HasColumnName("state_id");

                            j.IndexerProperty<long>("DiagnosisId").HasColumnName("diagnosis_id");
                        });
            });

            modelBuilder.Entity<Test>(entity =>
            {
                entity.ToTable("tests");

                entity.HasIndex(e => e.TestName, "IX_tests_test_name")
                    .IsUnique();

                entity.Property(e => e.Id).HasColumnName("id");

                entity.Property(e => e.TestName).HasColumnName("test_name");

                entity.Property(e => e.UnitOfMeasure).HasColumnName("unit_of_measure");
            });

            modelBuilder.Entity<TestInterpretation>(entity =>
            {
                entity.ToTable("test_interpretation");

                entity.Property(e => e.Id).HasColumnName("id");

                entity.Property(e => e.InterpretationName).HasColumnName("interpretation_name");

                entity.Property(e => e.NormId).HasColumnName("norm_id");

                entity.Property(e => e.ResultingStateId).HasColumnName("resulting_state_id");

                entity.Property(e => e.SpeciesId).HasColumnName("species_id");

                entity.Property(e => e.TestId).HasColumnName("test_id");

                entity.HasOne(d => d.Norm)
                    .WithMany(p => p.TestInterpretations)
                    .HasForeignKey(d => d.NormId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(d => d.ResultingState)
                    .WithMany(p => p.TestInterpretations)
                    .HasForeignKey(d => d.ResultingStateId);

                entity.HasOne(d => d.Species)
                    .WithMany(p => p.TestInterpretations)
                    .HasForeignKey(d => d.SpeciesId)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                entity.HasOne(d => d.Test)
                    .WithMany(p => p.TestInterpretations)
                    .HasForeignKey(d => d.TestId)
                    .OnDelete(DeleteBehavior.ClientSetNull);
            });

            modelBuilder.Entity<TestNorm>(entity =>
            {
                entity.ToTable("test_norms");

                entity.Property(e => e.Id).HasColumnName("id");

                entity.Property(e => e.NormMax).HasColumnName("norm_max");

                entity.Property(e => e.NormMin).HasColumnName("norm_min");

                entity.Property(e => e.SpeciesId).HasColumnName("species_id");

                entity.Property(e => e.TestId).HasColumnName("test_id");

                entity.HasOne(d => d.Species)
                    .WithMany(p => p.TestNorms)
                    .HasForeignKey(d => d.SpeciesId)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                entity.HasOne(d => d.Test)
                    .WithMany(p => p.TestNorms)
                    .HasForeignKey(d => d.TestId)
                    .OnDelete(DeleteBehavior.ClientSetNull);
            });

            modelBuilder.Entity<TestResult>(entity =>
            {
                entity.ToTable("test_results");

                entity.Property(e => e.Id).HasColumnName("id");

                entity.Property(e => e.Age).HasColumnName("age");

                entity.Property(e => e.Anamnesis).HasColumnName("anamnesis");

                entity.Property(e => e.CardNumber).HasColumnName("card_number");

                entity.Property(e => e.DoctorId).HasColumnName("doctor_id");

                entity.Property(e => e.Gender).HasColumnName("gender");

                entity.Property(e => e.PatientName).HasColumnName("patient_name");

                entity.Property(e => e.ResultValue).HasColumnName("result_value");

                entity.Property(e => e.SpeciesId).HasColumnName("species_id");

                entity.Property(e => e.TestDate).HasColumnName("test_date");

                entity.Property(e => e.TestId).HasColumnName("test_id");

                entity.HasOne(d => d.Doctor)
                    .WithMany(p => p.TestResults)
                    .HasForeignKey(d => d.DoctorId);

                entity.HasOne(d => d.Species)
                    .WithMany(p => p.TestResults)
                    .HasForeignKey(d => d.SpeciesId)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                entity.HasOne(d => d.Test)
                    .WithMany(p => p.TestResults)
                    .HasForeignKey(d => d.TestId)
                    .OnDelete(DeleteBehavior.ClientSetNull);
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("users");

                entity.HasIndex(e => e.Login, "IX_users_login")
                    .IsUnique();

                entity.Property(e => e.Id).HasColumnName("id");

                entity.Property(e => e.FullName).HasColumnName("full_name");

                entity.Property(e => e.Login).HasColumnName("login");

                entity.Property(e => e.PasswordHash).HasColumnName("password_hash");

                entity.Property(e => e.RoleId).HasColumnName("role_id");

                entity.HasOne(d => d.Role)
                    .WithMany(p => p.Users)
                    .HasForeignKey(d => d.RoleId)
                    .OnDelete(DeleteBehavior.ClientSetNull);
            });

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
        // ДАДАЦЬ ГЭТЫ МЕТАД УНУТР КЛАСА DIAGNOSTICSCONTEXT
        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            // 1. Шукаем, у якім кантэксце выкліканы запыт, каб дастаць токен (заглушка 6, калі токена няма)
            var httpContext = new HttpContextAccessor().HttpContext;
            var userIdClaim = httpContext?.User?.FindFirst("id")?.Value;
            long currentUserId = !string.IsNullOrEmpty(userIdClaim) ? long.Parse(userIdClaim) : 6;

            var auditEntries = new List<AuditEntryHelper>();

            // 2. Скануем Change Tracker і шукаем змены
            foreach (var entry in ChangeTracker.Entries())
            {
                // Не лагіруем саму табліцу логаў, каб не сысці ў бесканечны цыкл
                if (entry.Entity is AuditLog || entry.State == EntityState.Detached || entry.State == EntityState.Unchanged)
                    continue;

                var auditEntry = new AuditEntryHelper
                {
                    UserId = currentUserId,
                    TableName = entry.Metadata.GetTableName() ?? entry.Metadata.Name,
                    ActionType = entry.State.ToString() // Added, Modified, Deleted
                };

                auditEntries.Add(auditEntry);

                foreach (var property in entry.Properties)
                {
                    string propertyName = property.Metadata.Name;

                    // Захоўваем ID канкрэтнага радка, які змяняецца
                    if (property.Metadata.IsPrimaryKey())
                    {
                        auditEntry.RecordId = Convert.ToInt64(property.CurrentValue);
                        continue;
                    }

                    // Раскладваем змены па палічках
                    switch (entry.State)
                    {
                        case EntityState.Added:
                            auditEntry.NewValues[propertyName] = property.CurrentValue;
                            break;

                        case EntityState.Deleted:
                            auditEntry.OldValues[propertyName] = property.OriginalValue;
                            break;

                        case EntityState.Modified:
                            // Запісваем ТОЛЬКІ тыя палі, якія рэальна змяніліся ў WPF!
                            if (property.IsModified)
                            {
                                auditEntry.OldValues[propertyName] = property.OriginalValue;
                                auditEntry.NewValues[propertyName] = property.CurrentValue;
                            }
                            break;
                    }
                }
            }

            // 3. Запісваем вынікі ў вашу табліцу логаў
            foreach (var entry in auditEntries)
            {
                var log = new AuditLog
                {
                    UserId = entry.UserId,
                    ActionType = entry.ActionType, // "Added", "Modified", "Deleted"
                    TableName = entry.TableName,   // "TestResults"
                    RecordId = entry.RecordId,     // ID радка

                    // Ператвараем змены ў тэкст JSON для SQLite
                    OldValue = entry.OldValues.Any() ? System.Text.Json.JsonSerializer.Serialize(entry.OldValues) : null,
                    NewValue = entry.NewValues.Any() ? System.Text.Json.JsonSerializer.Serialize(entry.NewValues) : null,
                    ChangeDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                this.Set<AuditLog>().Add(log);
            }

            // 4. Запускаем стандартнае захаванне
            return await base.SaveChangesAsync(cancellationToken);
        }

        // Дапаможны клас 
        internal class AuditEntryHelper
        {
            public long UserId { get; set; }
            public string TableName { get; set; } = string.Empty;
            public string ActionType { get; set; } = string.Empty;
            public long RecordId { get; set; }
            public Dictionary<string, object?> OldValues { get; } = new();
            public Dictionary<string, object?> NewValues { get; } = new();
        }

    }
}
