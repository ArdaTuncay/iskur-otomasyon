using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Öğrencinin bir plan günündeki QR giriş ve çıkış kaydı. Her plan gününe en fazla bir kayıt (AppDbContext'teki ilişki):
// giriş yapılınca açılır, çıkış yapılınca CheckOutAt ve Hours dolar. Öğrenci, tarih ve birim plan gününden gelir.
// Devamsızlık burada tutulmaz; "onaylı plan günü var ama kayıt yok" sorgusuyla hesaplanır (AbsenceRules).
public class Attendance
{
    public int Id { get; set; }

    public int PlanDayId { get; set; }
    public PlanDay PlanDay { get; set; } = null!;

    public DateTime CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }

    // Çıkışta yazılır: vardiyanın saati (tam gün 7, yarım gün 3,5); ayarlar sonradan değişse de eski kayıt bozulmaz
    [Precision(3, 1)]
    public decimal? Hours { get; set; }

    // Kayıt anında hesaplanıp saklanır: vardiya başlangıcı + tolerans sonrası giriş, giriş anı bir dersin saatinde
    public bool IsLate { get; set; }
    public bool HasLessonConflict { get; set; }
}
