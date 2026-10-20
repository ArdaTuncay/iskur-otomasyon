using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Öğrencinin bir günkü QR giriş ve çıkış kaydı.
// Günde tek kayıt: giriş yapılınca açılır, çıkış yapılınca CheckOutAt dolar.
// Devamsızlık burada tutulmaz; "onaylı seçim var ama kayıt yok" sorgusuyla hesaplanır.
[Index(nameof(StudentId), nameof(WorkDate), IsUnique = true)]
public class Attendance
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    // QR'ın okutulduğu birim
    public int UnitId { get; set; }
    public Unit Unit { get; set; } = null!;

    public DateOnly WorkDate { get; set; }

    public DateTime CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }

    // Kayıt anında hesaplanıp saklanır; ayarlar sonradan değişse de eski kayıt bozulmaz
    // Bağlı olduğu plan günü (C1'de eklendi; geçiş bitince StudentId, WorkDate ve UnitId kalkar, bu alan zorunlu olur)
    public int? PlanDayId { get; set; }
    public PlanDay? PlanDay { get; set; }

    // Çıkışta yazılır: vardiyanın saati (tam gün 7, yarım gün 3,5); ayarlar sonradan değişse de eski kayıt bozulmaz
    [Precision(3, 1)]
    public decimal? Hours { get; set; }

    public bool IsLate { get; set; }
    public bool HasLessonConflict { get; set; }
}
