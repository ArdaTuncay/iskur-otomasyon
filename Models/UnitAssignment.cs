namespace IskurOtomasyon.Models;

// Öğrencinin çalıştığı birim ve birim geçmişi. Birim değişince eski satırın bitişi dolar, yeni satır açılır.
// Bitişi boş olan satır güncel birimdir; öğrencinin en fazla bir güncel birimi olur (AppDbContext'teki indeks).
public class UnitAssignment
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int UnitId { get; set; }
    public Unit Unit { get; set; } = null!;

    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    // Atayan (Fakülte Yönetimi); boşsa sistem (kurulum, geçiş)
    public int? AssignedByUserId { get; set; }
    public User? AssignedByUser { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
