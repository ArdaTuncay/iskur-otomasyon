using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Öğrencinin seçtiği bir çalışma günü ve personelin bu seçime verdiği karar (bekliyor, onaylandı, reddedildi).
// Bir öğrenci aynı tarihi iki kez seçemez. Reddedilen günü yeniden seçerse eski satır Pending'e çevrilir.
[Index(nameof(StudentId), nameof(WorkDate), IsUnique = true)]
public class WorkDaySelection
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int TermId { get; set; }
    public Term Term { get; set; } = null!;

    // Seçim anındaki birim: öğrenci sonradan birim değiştirse bile geçmiş kontenjan sayıları bozulmaz
    public int UnitId { get; set; }
    public Unit Unit { get; set; } = null!;

    // Haftanın günü değil gerçek tarih (ileride aylık seçime geçilebilsin)
    public DateOnly WorkDate { get; set; }

    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? DecidedByUserId { get; set; }
    public User? DecidedByUser { get; set; }
    public DateTime? DecidedAt { get; set; }
}
