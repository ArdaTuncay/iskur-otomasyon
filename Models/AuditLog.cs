using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// "Kim neyi ne zaman yaptı" kaydı. Öğrenciye bağlı kayıtlar o öğrencinin işlem geçmişini ve
// kişisel verisine kimin baktığını gösterir (indeks bu sorgu için).
[Index(nameof(StudentId), nameof(CreatedAt))]
public class AuditLog
{
    public int Id { get; set; }

    // Sistemin kendi yaptığı işlemlerde boş kalır
    public int? UserId { get; set; }
    public User? User { get; set; }

    // Kaydın ilgili olduğu öğrenci; genel işlemlerde (ayar, birim) boş kalır
    public int? StudentId { get; set; }
    public Student? Student { get; set; }

    [MaxLength(100)]
    public string Action { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Detail { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
