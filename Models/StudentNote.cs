using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Danışmanın öğrenci hakkındaki, göreve bağlı olmayan tarihli notu. Bölüm başkanı ve Fakülte Yönetimi okur, öğrenci görmez.
public class StudentNote
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int AuthorUserId { get; set; }
    public User AuthorUser { get; set; } = null!;

    [MaxLength(1000)]
    public string Text { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
