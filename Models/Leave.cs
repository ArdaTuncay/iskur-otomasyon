using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Öğrencinin izinli günü (19 Kasım toplantısı): onaylı planındaki tek bir çalışma günü. Tek tür (İzin), gerekçe yok,
// onay yok: öğrenci "İzin al" deyince kaydedilir ve hemen haktan düşer. Eski İzin/Mazeret/Sağlık raporu talepleri kalktı.
// Geri alınan izin silinmez: CancelledAt dolar, haktan düşmez, listede "Geri alındı" görünür (geçmiş korunur).
public class Leave
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public DateOnly Date { get; set; }

    // Haktan düşen gün: plan günü tam günse 1, yarım günse 0,5. İzin alındığı anda plandan yazılır.
    [Precision(3, 1)]
    public decimal Days { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAt { get; set; }
}
