using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Öğrencinin haftalık ders programındaki bir ders. Çalışma saatiyle çakışan günler buradan hesaplanır.
public class Lesson
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int TermId { get; set; }
    public Term Term { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;
}
