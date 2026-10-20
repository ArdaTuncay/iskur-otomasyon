using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Öğrencinin bir aylık çalışma planı. Onay ay bazındadır: Fakülte Yönetimi planın tamamını onaylar ya da gerekçeyle
// reddeder, öğrenci düzeltip yeniden gönderir. Her öğrencinin her ay için tek planı olur; önceki aylar ayrı satırlarda kalır.
// Gönderme, onay, ret ve değişiklikler öğrenciye bağlı işlem kaydına (AuditLogs) yazılır.
[Index(nameof(StudentId), nameof(Year), nameof(Month), IsUnique = true)]
public class MonthlyPlan
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int Year { get; set; }
    public int Month { get; set; }   // 1–12

    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;

    // Dersli gün seçildiyse öğrencinin açıklaması (o durumda zorunlu); plan başına tek not
    [MaxLength(500)]
    public string? StudentNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;   // ilk gönderim
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;   // son değişiklik

    public int? DecidedByUserId { get; set; }
    public User? DecidedByUser { get; set; }
    public DateTime? DecidedAt { get; set; }

    [MaxLength(500)]
    public string? RejectReason { get; set; }   // son ret gerekçesi (öncekiler işlem kaydında)

    public List<PlanDay> Days { get; set; } = new();
}
