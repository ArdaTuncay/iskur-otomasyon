using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// İzin, mazeret ve sağlık raporu talebi. "Request" adı controller içindeki HttpRequest ile karıştığı için AbsenceRequest.
public class AbsenceRequest
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public RequestType Type { get; set; }

    // Mazeret tek gündür: EndDate = StartDate
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    // Gerekçe zorunlu, açıklama isteğe bağlı
    [MaxLength(200)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    // Aralıktaki planlı çalışma günleri (yarım gün 0,5; tatil ve plansız gün sayılmaz). Gönderimde hesaplanır,
    // onayda yeniden hesaplanıp sabitlenir. İzin hakkı bu sayılardan hesaplanır (LeaveRules).
    [Precision(4, 1)]
    public decimal DurationDays { get; set; }

    // Dosya wwwroot dışında saklanır; burada sadece göreli yol durur
    [MaxLength(260)]
    public string? AttachmentPath { get; set; }

    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? DecidedByUserId { get; set; }
    public User? DecidedByUser { get; set; }
    public DateTime? DecidedAt { get; set; }
}
