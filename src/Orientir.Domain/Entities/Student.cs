using Orientir.Domain.Enums;

namespace Orientir.Domain.Entities;

public class Student
{
    /// <summary>PK и FK на Users.Id (один-к-одному).</summary>
    public int UserId { get; set; }

    public Gender Gender { get; set; }

    public DateOnly BirthDate { get; set; }

    /// <summary>Год поступления в 1-й класс.</summary>
    public int EnrollmentYear { get; set; }

    /// <summary>Буква класса (А, Б, В...).</summary>
    public char ClassLetter { get; set; }

    // ── Вычисляемые свойства (не хранятся в БД) ────────────────────────

    /// <summary>
    /// Текущий класс: (текущий учебный год) − enrollmentYear + 1.
    /// Учебный год начинается 1 сентября.
    /// </summary>
    public int CurrentClass
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var academicYear = today.Month >= 9 ? today.Year : today.Year - 1;
            return academicYear - EnrollmentYear + 1;
        }
    }

    /// <summary>
    /// Текущий возраст в полных годах.
    /// </summary>
    public int CurrentAge
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var age = today.Year - BirthDate.Year;
            if (today < BirthDate.AddYears(age)) age--;
            return age;
        }
    }

    // ── Навигационные свойства ──────────────────────────────────────────
    public User User { get; set; } = null!;
}
