using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Görevle ilgili bir değerlendirme ya da durum değişikliği (tarihli). Düzenlenmez, silinmez.
public class TaskUpdate
{
    public int Id { get; set; }

    public int StudentTaskId { get; set; }
    public StudentTask StudentTask { get; set; } = null!;

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    [MaxLength(1000)]
    public string? Note { get; set; }

    // Bu değerlendirmeden sonraki durum
    public bool IsCompleted { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
