using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Öğrencinin İŞKUR programına bir katılım dönemi. Bitişi boş olan dönem açıktır: öğrenci aktiftir.
// Programa yeniden katılan öğrenciye yeni satır açılır, eski dönemler silinmez. İlişik kesme kararı da bitiş bilgisidir.
public class ProgramPeriod
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    // Bitişin türü ve açıklaması (ilişik kesmede karar gerekçesi); dönem açıkken boş
    public ProgramEndKind? EndKind { get; set; }

    [MaxLength(500)]
    public string? EndReason { get; set; }

    // Bitişi kaydeden kullanıcı ve kaydettiği an
    public int? EndedByUserId { get; set; }
    public User? EndedByUser { get; set; }
    public DateTime? EndedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
