using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// İzin ve mazeret talebi. "Request" adı controller içindeki HttpRequest ile karıştığı için AbsenceRequest.
public class AbsenceRequest
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public RequestType Type { get; set; }

    // Mazeret tek gündür: EndDate = StartDate
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    // Dosya wwwroot dışında saklanır; burada sadece göreli yol durur
    [MaxLength(260)]
    public string? AttachmentPath { get; set; }

    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? DecidedByUserId { get; set; }
    public User? DecidedByUser { get; set; }
    public DateTime? DecidedAt { get; set; }
}
