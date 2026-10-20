namespace IskurOtomasyon.Models;

// Öğrencinin danışmanı. Danışman değişince eski satırın bitişi dolar, yeni satır açılır; danışman geçmişi kaybolmaz.
// Bitişi boş olan satır güncel danışmandır. Danışman, rolü Advisor ya da DepartmentHead olan kullanıcıdır.
public class AdvisorAssignment
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int AdvisorUserId { get; set; }
    public User AdvisorUser { get; set; } = null!;

    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    // Atayan bölüm başkanı; boşsa sistem (kurulum)
    public int? AssignedByUserId { get; set; }
    public User? AssignedByUser { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
