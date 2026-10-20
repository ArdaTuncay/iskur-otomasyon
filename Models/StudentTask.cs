using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Danışmanın öğrenciye verdiği görev. Durum için ayrı sütun yok: CompletedAt doluysa Tamamlandı, boşsa Tamamlanmadı.
// Her durum değişikliği ve değerlendirme TaskUpdates'e yeni satır olarak yazılır; eski değerlendirmeler silinmez.
public class StudentTask
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int AdvisorUserId { get; set; }
    public User AdvisorUser { get; set; } = null!;

    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    public DateOnly AssignedAt { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateOnly? CompletedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<TaskUpdate> Updates { get; set; } = new();
}
