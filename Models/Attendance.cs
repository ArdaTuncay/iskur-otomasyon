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
    public bool IsLate { get; set; }
    public bool HasLessonConflict { get; set; }
}
