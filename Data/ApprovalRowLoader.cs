using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Onaylar sayfasındaki satırları veritabanından okuyup hazırlar (controller 150 satırı geçmesin diye ayrıldı).
// İki liste de aynı kuralı izler: bekleyen kayıtlar + bugün karar verilenler.
public class ApprovalRowLoader
{
    private readonly AppDbContext _db;

    public ApprovalRowLoader(AppDbContext db)
    {
        _db = db;
    }

    // Gün seçimi satırları. Aynı öğrencinin aynı haftadaki, aynı durumdaki günleri tek satır olur
    // ("Salı, Perşembe · 19 – 23 Ekim haftası"). Tarihi geçmiş bekleyen günler ayrı satırdır: onaylanamaz, reddedilir.
    public async Task<List<ApprovalRow>> GetDayRowsAsync(WorkDayRules rules, DateTime startOfToday)
    {
        var selections = await _db.WorkDaySelections
            .Include(s => s.Student.User)
            .Include(s => s.Student.Department)
            .Include(s => s.Unit)
            .Where(s => s.Status == ApprovalStatus.Pending || s.DecidedAt >= startOfToday)
            .ToListAsync();

        // Satırların notu için gereken yan bilgiler: dersler, aynı günlerdeki tüm seçimler (kontenjan), girişler
        var studentIds = selections.Select(s => s.StudentId).Distinct().ToList();
        var dates = selections.Select(s => s.WorkDate).Distinct().ToList();
        var lessons = await _db.Lessons.Where(l => studentIds.Contains(l.StudentId) && l.Term.IsActive).ToListAsync();
        var sameDaySelections = await _db.WorkDaySelections.Where(s => dates.Contains(s.WorkDate)).ToListAsync();
        var attendances = await _db.Attendances
            .Where(a => studentIds.Contains(a.StudentId) && dates.Contains(a.WorkDate))
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var groups = selections
            .GroupBy(s => new
            {
                s.StudentId,
                Monday = WorkDayRules.StartOfWeek(s.WorkDate),
                s.Status,
                IsExpired = s.Status == ApprovalStatus.Pending && s.WorkDate < today
            })
            .OrderBy(g => g.Min(s => s.WorkDate))
            .ThenBy(g => g.First().Student.User.FullName);

        var rows = new List<ApprovalRow>();
        foreach (var group in groups)
        {
            var days = group.OrderBy(s => s.WorkDate).ToList();
            var first = days[0];

            var conflictDays = days
                .Where(d => rules.HasLessonConflict(lessons.Where(l => l.StudentId == d.StudentId && l.DayOfWeek == d.WorkDate.DayOfWeek)))
                .Select(d => d.WorkDate.ToString("dddd"))
                .ToList();
            var note = "Ders çakışması yok";
            if (conflictDays.Count > 0) note = "Ders çakışması var (" + string.Join(", ", conflictDays) + ")";

            var quotas = days.Select(d => $"{d.WorkDate:dddd} {rules.CountQuotaUsed(sameDaySelections, d.UnitId, d.WorkDate)}/{d.Unit.DailyQuota}");
            note += $" · {first.Unit.Name} kontenjanı: {string.Join(", ", quotas)}";

            // Girişi (Attendance) olan bir günün kararı geri alınamaz
            var hasEntry = days.Any(d => attendances.Any(a => a.StudentId == d.StudentId && a.WorkDate == d.WorkDate));

            rows.Add(new ApprovalRow
            {
                Ids = days.Select(d => d.Id).ToList(),
                StudentName = first.Student.User.FullName,
                Department = first.Student.Department.Name,
                Title = string.Join(", ", days.Select(d => d.WorkDate.ToString("dddd"))) + " · " + DateText.WeekTitle(group.Key.Monday),
                Note = note,
                Status = group.Key.Status,
                CanUndo = !hasEntry,
                IsExpired = group.Key.IsExpired
            });
        }
        return rows;
    }

    // İzin / mazeret satırları, her talep bir satır
    public async Task<List<ApprovalRow>> GetRequestRowsAsync(DateTime startOfToday)
    {
        var requests = await _db.AbsenceRequests
            .Include(r => r.Student.User)
            .Include(r => r.Student.Department)
            .Where(r => r.Status == ApprovalStatus.Pending || r.DecidedAt >= startOfToday)
            .OrderBy(r => r.StartDate)
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var rows = new List<ApprovalRow>();
        foreach (var request in requests)
        {
            var title = DateText.Range(request.StartDate, request.EndDate);
            if (request.StartDate == today && request.EndDate == today) title += " (bugün)";

            rows.Add(new ApprovalRow
            {
                Ids = new List<int> { request.Id },
                StudentName = request.Student.User.FullName,
                Department = request.Student.Department.Name,
                TypeLabel = request.Type == RequestType.Leave ? "İzin" : "Mazeret",
                RequestType = request.Type,
                Title = title,
                Note = "Açıklama: " + request.Description,
                HasAttachment = request.AttachmentPath != null,
                Status = request.Status,
                CanUndo = true
            });
        }
        return rows;
    }
}
