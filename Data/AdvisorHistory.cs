using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencinin danışman geçmişi, en yeni önce. Öğrenciler sayfasının detay paneli ve danışman atama formu kullanır.
public static class AdvisorHistory
{
    public static async Task<List<AdvisorRow>> LoadAsync(AppDbContext db, int studentId)
    {
        var assignments = await db.AdvisorAssignments.Include(a => a.AdvisorUser)
            .Where(a => a.StudentId == studentId)
            .OrderByDescending(a => a.StartDate).ThenByDescending(a => a.Id)
            .ToListAsync();

        var rows = new List<AdvisorRow>();
        foreach (var assignment in assignments)
        {
            // "20 Eki 2026 – devam ediyor" ya da "1 Eyl 2026 – 19 Eki 2026"
            var end = assignment.EndDate == null ? "devam ediyor" : assignment.EndDate.Value.ToString("d MMM yyyy");
            rows.Add(new AdvisorRow
            {
                Name = assignment.AdvisorUser.FullName,
                Period = assignment.StartDate.ToString("d MMM yyyy") + " – " + end,
                IsCurrent = assignment.EndDate == null
            });
        }
        return rows;
    }
}
