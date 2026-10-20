using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Danışmanın devamsızlık bildirimi ve izlediği yol: danışman → bölüm başkanı → (gerekirse) dekanlık → kapatıldı.
// Bölüm başkanının ve Fakülte Yönetimi'nin "Bildirimler" listesi bu tablodur; ayrıca e-posta gider.
public class AbsenceReport
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int ReportedByUserId { get; set; }
    public User ReportedByUser { get; set; } = null!;

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public ReportStatus Status { get; set; } = ReportStatus.AtDepartmentHead;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Bölüm başkanı dekanlığa iletirse
    public int? ForwardedByUserId { get; set; }
    public User? ForwardedByUser { get; set; }
    public DateTime? ForwardedAt { get; set; }
    [MaxLength(500)]
    public string? ForwardNote { get; set; }

    // Bölüm başkanı ya da dekanlık kapatırsa
    public int? ClosedByUserId { get; set; }
    public User? ClosedByUser { get; set; }
    public DateTime? ClosedAt { get; set; }
    [MaxLength(500)]
    public string? CloseNote { get; set; }
}
