using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencinin danışman geçmişi, en yeni önce. Öğrenciler sayfasının detay paneli ve danışman atama formu kullanır.
// Filtrelerdeki danışman seçenekleri de burada (Öğrenciler ve Filtreli raporlar aynı listeyi kullanır).
public static class AdvisorHistory
{
    // Kapsamdaki öğrencilerin güncel danışmanları, ada göre
    public static async Task<List<User>> CurrentAdvisorsAsync(AppDbContext db, IQueryable<Student> visible)
    {
        var visibleIds = visible.Select(s => s.Id);
        var advisors = await db.AdvisorAssignments.Where(a => a.EndDate == null && visibleIds.Contains(a.StudentId))
            .Select(a => a.AdvisorUser).Distinct().ToListAsync();
        return advisors.OrderBy(u => u.FullName, TurkishText.Comparer).ToList();
    }

    public static async Task<List<HistoryRow>> LoadAsync(AppDbContext db, int studentId)
    {
        var assignments = await db.AdvisorAssignments.Include(a => a.AdvisorUser)
            .Where(a => a.StudentId == studentId)
            .OrderByDescending(a => a.StartDate).ThenByDescending(a => a.Id)
            .ToListAsync();

        var rows = new List<HistoryRow>();
        foreach (var assignment in assignments)
        {
            // "20 Eki 2026 – devam ediyor" ya da "1 Eyl 2026 – 19 Eki 2026"
            var end = assignment.EndDate == null ? "devam ediyor" : assignment.EndDate.Value.ToString("d MMM yyyy");
            rows.Add(new HistoryRow
            {
                Name = assignment.AdvisorUser.FullName,
                Period = assignment.StartDate.ToString("d MMM yyyy") + " – " + end,
                IsCurrent = assignment.EndDate == null
            });
        }
        return rows;
    }
}
