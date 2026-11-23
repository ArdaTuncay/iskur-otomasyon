namespace IskurOtomasyon.Models;

// Öğrencinin izinli günü (19 Kasım toplantısı): onaylı planındaki tek bir çalışma günü. Tek tür (İzin), gerekçe yok,
// onay yok: öğrenci "İzin al" deyince kaydedilir ve hemen haktan 1 gün düşer. Eski İzin/Mazeret/Sağlık raporu talepleri kalktı.
// Geri alınan izin silinmez: CancelledAt dolar, haktan düşmez, listede "Geri alındı" görünür (geçmiş korunur).
public class Leave
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public DateOnly Date { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAt { get; set; }
}
