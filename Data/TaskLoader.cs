using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencinin görevleri (en yeni önce) ve danışman notları. Personelin sayfası değerlendirmeleriyle, öğrencinin sayfası
// değerlendirmeler olmadan kullanır. Yazma yetkisi: öğrencinin güncel danışmanı (bölüm başkanı danışmansa o da).
public static class TaskLoader
{
    public static async Task<List<TaskRow>> TasksAsync(AppDbContext db, int studentId, bool withUpdates)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var tasks = await db.StudentTasks.Include(t => t.AdvisorUser).Include(t => t.Updates).ThenInclude(u => u.User)
            .Where(t => t.StudentId == studentId)
            .OrderByDescending(t => t.AssignedAt).ThenByDescending(t => t.Id).ToListAsync();

        var rows = new List<TaskRow>();
        foreach (var task in tasks)
        {
            var (status, chip) = TaskRules.Status(task, today);
            var dates = $"Atandı {task.AssignedAt:d MMM yyyy}";
            if (task.DueDate != null) dates += $" · Hedef {task.DueDate.Value:d MMM yyyy}";
            var row = new TaskRow
            {
                Id = task.Id, Title = task.Title, Description = task.Description, Status = status, ChipClass = chip,
                Dates = dates + " · " + task.AdvisorUser.FullName, IsCompleted = task.CompletedAt != null
            };
            if (withUpdates)
            {
                foreach (var update in task.Updates.OrderByDescending(u => u.CreatedAt))
                {
                    var state = update.IsCompleted ? "Tamamlandı" : "Tamamlanmadı";
                    var text = string.IsNullOrEmpty(update.Note) ? state : $"{state}: {update.Note}";
                    row.Updates.Add(new NoteRow { Text = text, Meta = $"{update.User.FullName} · {update.CreatedAt.ToLocalTime():d MMMM HH:mm}" });
                }
            }
            rows.Add(row);
        }
        return rows;
    }

    public static async Task<List<NoteRow>> NotesAsync(AppDbContext db, int studentId)
    {
        var notes = await db.StudentNotes.Include(n => n.AuthorUser)
            .Where(n => n.StudentId == studentId).OrderByDescending(n => n.CreatedAt).ToListAsync();
        return notes.Select(n => new NoteRow { Text = n.Text, Meta = $"{n.AuthorUser.FullName} · {n.CreatedAt.ToLocalTime():d MMMM yyyy HH:mm}" }).ToList();
    }

    public static Task<bool> IsCurrentAdvisorAsync(AppDbContext db, int userId, int studentId)
    {
        return db.AdvisorAssignments.AnyAsync(a => a.StudentId == studentId && a.AdvisorUserId == userId && a.EndDate == null);
    }
}
