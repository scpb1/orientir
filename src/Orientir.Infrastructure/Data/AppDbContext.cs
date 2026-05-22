using Microsoft.EntityFrameworkCore;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;

namespace Orientir.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User>          Users          => Set<User>();
    public DbSet<PsychologistStudentBookmark> PsychologistStudentBookmarks => Set<PsychologistStudentBookmark>();
    public DbSet<Student>       Students       => Set<Student>();
    public DbSet<Test>          Tests          => Set<Test>();
    public DbSet<Scale>         Scales         => Set<Scale>();
    public DbSet<Question>      Questions      => Set<Question>();
    public DbSet<QuestionScale> QuestionScales => Set<QuestionScale>();
    public DbSet<AnswerOption>  AnswerOptions  => Set<AnswerOption>();
    public DbSet<TestKey>       TestKeys       => Set<TestKey>();
    public DbSet<TestSession>   TestSessions   => Set<TestSession>();
    public DbSet<SessionAnswer> SessionAnswers => Set<SessionAnswer>();
    public DbSet<ScaleScore>    ScaleScores    => Set<ScaleScore>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureUser(modelBuilder);
        ConfigurePsychologistStudentBookmark(modelBuilder);
        ConfigureStudent(modelBuilder);
        ConfigureTest(modelBuilder);
        ConfigureScale(modelBuilder);
        ConfigureQuestion(modelBuilder);
        ConfigureQuestionScale(modelBuilder);
        ConfigureAnswerOption(modelBuilder);
        ConfigureTestKey(modelBuilder);
        ConfigureTestSession(modelBuilder);
        ConfigureSessionAnswer(modelBuilder);
        ConfigureScaleScore(modelBuilder);

        SeedSystemScales(modelBuilder);
    }

    // ── Конфигурации таблиц ─────────────────────────────────────────────

    private static void ConfigureUser(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Login).IsUnique();
            e.Property(x => x.FullName).HasMaxLength(300).IsRequired();
            e.Property(x => x.Login).HasMaxLength(200).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
            e.Property(x => x.PsychologistVisiblePassword).HasMaxLength(128);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
        });
    }

    private static void ConfigurePsychologistStudentBookmark(ModelBuilder b)
    {
        b.Entity<PsychologistStudentBookmark>(e =>
        {
            e.HasKey(x => new { x.PsychologistUserId, x.StudentUserId });
            e.Property(x => x.Note).HasMaxLength(2000);
            e.Property(x => x.UpdatedAt).IsRequired();

            e.HasOne(x => x.Psychologist)
                .WithMany()
                .HasForeignKey(x => x.PsychologistUserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Student)
                .WithMany()
                .HasForeignKey(x => x.StudentUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureStudent(ModelBuilder b)
    {
        b.Entity<Student>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.Gender).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.ClassLetter).HasMaxLength(2);

            // Уникальный индекс для предотвращения дубликатов студентов
            e.HasIndex(x => new { x.BirthDate, x.EnrollmentYear, x.ClassLetter });

            // Вычисляемые свойства не хранятся в БД
            e.Ignore(x => x.CurrentAge);
            e.Ignore(x => x.CurrentClass);

            e.HasOne(x => x.User)
             .WithOne(x => x.Student)
             .HasForeignKey<Student>(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureTest(ModelBuilder b)
    {
        b.Entity<Test>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Name).IsUnique();
            e.HasIndex(x => x.AccessCode).IsUnique();
            e.Property(x => x.Name).HasMaxLength(300).IsRequired();
            e.Property(x => x.AccessCode).HasMaxLength(6).IsRequired();
            e.Property(x => x.Mode).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Gender).HasConversion<string>().HasMaxLength(10);

            // Вспомогательное вычисляемое свойство не хранится
            e.Ignore(x => x.EffectiveTimeLimit);

            e.HasOne(x => x.Owner)
             .WithMany(x => x.OwnedTests)
             .HasForeignKey(x => x.OwnerId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureScale(ModelBuilder b)
    {
        b.Entity<Scale>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(30).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
        });
    }

    private static void ConfigureQuestion(ModelBuilder b)
    {
        b.Entity<Question>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TestId, x.Number }).IsUnique();
            e.Property(x => x.Direction).HasConversion<string>().HasMaxLength(20);

            e.HasOne(x => x.Test)
             .WithMany(x => x.Questions)
             .HasForeignKey(x => x.TestId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureQuestionScale(ModelBuilder b)
    {
        b.Entity<QuestionScale>(e =>
        {
            e.HasKey(x => new { x.QuestionId, x.ScaleId });

            e.HasOne(x => x.Question)
             .WithMany(x => x.QuestionScales)
             .HasForeignKey(x => x.QuestionId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Scale)
             .WithMany(x => x.QuestionScales)
             .HasForeignKey(x => x.ScaleId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureAnswerOption(ModelBuilder b)
    {
        b.Entity<AnswerOption>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Text).HasMaxLength(500).IsRequired();
            e.Property(x => x.Score).HasPrecision(10, 4);

            e.HasOne(x => x.Question)
             .WithMany(x => x.AnswerOptions)
             .HasForeignKey(x => x.QuestionId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Scale)
             .WithMany(x => x.AnswerOptions)
             .HasForeignKey(x => x.ScaleId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureTestKey(ModelBuilder b)
    {
        b.Entity<TestKey>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TestId, x.CheckNumber }).IsUnique();
            e.Property(x => x.CheckName).HasMaxLength(300).IsRequired();
            e.Property(x => x.CheckType).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Parameter).HasMaxLength(1000).IsRequired();
            e.Property(x => x.ScoreLow).HasPrecision(10, 4);
            e.Property(x => x.ScoreHigh).HasPrecision(10, 4);
            e.Property(x => x.Gender).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Color).HasMaxLength(7);
            e.Property(x => x.Risk).HasPrecision(10, 4);

            e.HasOne(x => x.Test)
             .WithMany(x => x.TestKeys)
             .HasForeignKey(x => x.TestId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureTestSession(ModelBuilder b)
    {
        b.Entity<TestSession>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasOne(x => x.Test)
             .WithMany(x => x.TestSessions)
             .HasForeignKey(x => x.TestId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Student)
             .WithMany(x => x.TestSessions)
             .HasForeignKey(x => x.StudentId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureSessionAnswer(ModelBuilder b)
    {
        b.Entity<SessionAnswer>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.AnsweredInSec).HasPrecision(8, 3);

            // Уникальный индекс для предотвращения дублирования ответов на один вопрос
            e.HasIndex(x => new { x.SessionId, x.QuestionId }).IsUnique();

            e.HasOne(x => x.Session)
             .WithMany(x => x.SessionAnswers)
             .HasForeignKey(x => x.SessionId)
             .OnDelete(DeleteBehavior.Cascade);

            // Question и AnswerOption — Restrict, чтобы не удалить историю
            e.HasOne(x => x.Question)
             .WithMany(x => x.SessionAnswers)
             .HasForeignKey(x => x.QuestionId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.AnswerOption)
             .WithMany(x => x.SessionAnswers)
             .HasForeignKey(x => x.AnswerOptionId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureScaleScore(ModelBuilder b)
    {
        b.Entity<ScaleScore>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Score).HasPrecision(10, 4);
            e.Property(x => x.RiskScore).HasPrecision(10, 4);

            e.HasOne(x => x.Session)
             .WithMany(x => x.ScaleScores)
             .HasForeignKey(x => x.SessionId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Scale)
             .WithMany(x => x.ScaleScores)
             .HasForeignKey(x => x.ScaleId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // ── Seed данных ─────────────────────────────────────────────────────

    /// <summary>
    /// Предустановленные системные шкалы.
    /// Создаются один раз при первой миграции.
    /// </summary>
    private static void SeedSystemScales(ModelBuilder b)
    {
        b.Entity<Scale>().HasData(
            new Scale { Id = 1, Code = Scale.CodeOsn,   Name = "Основная",            IsSystem = true },
            new Scale { Id = 2, Code = Scale.CodeTimeB, Name = "Слишком быстро",       IsSystem = true },
            new Scale { Id = 3, Code = Scale.CodeTimeD, Name = "Слишком долго",        IsSystem = true },
            new Scale { Id = 4, Code = Scale.CodeRisk,  Name = "Суммарный риск",       IsSystem = true }
        );
    }
}
