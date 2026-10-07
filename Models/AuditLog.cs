using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// "Kim neyi ne zaman değiştirdi" kaydı. Tablo şimdi kurulur, kayıt yazma Aşama 6'da.
public class AuditLog
{
    public int Id { get; set; }

    // Sistemin kendi yaptığı işlemlerde boş kalır
    public int? UserId { get; set; }
    public User? User { get; set; }

    [MaxLength(100)]
    public string Action { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Detail { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
