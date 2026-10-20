using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Onaylar sayfasındaki satırları veritabanından okuyup hazırlar (controller 150 satırı geçmesin diye ayrıldı).
// İki liste de aynı kuralı izler: bekleyen kayıtlar + bugün karar verilenler (aylık planlar ve izin/mazeret talepleri).
public class ApprovalRowLoader
{
    private readonly AppDbContext _db;

    public ApprovalRowLoader(AppDbContext db)
    {
        _db = db;
    }

    // Aylık plan satırları, her plan bir satır: "Kasım 2026 planı · 12 gün (2 yarım) · 77 saat". Notta dersli günler ve
    // öğrencinin açıklaması, birim ve kontenjanı aşan günler yer alır. Ayı geçmiş bekleyen plan onaylanamaz, reddedilir.
    public async Task<List<ApprovalRow>> GetPlanRowsAsync(WorkDayRules rules, DateTime startOfToday)
    {
        var plans = await _db.MonthlyPlans
            .Include(p => p.Student.User).Include(p => p.Student.Department)
            .Include(p => p.Days).ThenInclude(d => d.Unit)
            .Include(p => p.Days).ThenInclude(d => d.Attendance)
            .Where(p => p.Status == ApprovalStatus.Pending || p.DecidedAt >= startOfToday)
            .OrderBy(p => p.Year).ThenBy(p => p.Month)
            .ToListAsync();

        // Kontenjan: bu planlardaki günlerin birim+tarihine düşen yer tutan (bekleyen + onaylı) gün sayısı
        var dates = plans.SelectMany(p => p.Days).Select(d => d.WorkDate).Distinct().ToList();
        var holding = await PlanDayQueries.Holding(_db).Where(d => dates.Contains(d.WorkDate))
            .GroupBy(d => new { d.UnitId, d.WorkDate }).Select(g => new { g.Key.UnitId, g.Key.WorkDate, Count = g.Count() })
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var rows = new List<ApprovalRow>();
        foreach (var plan in plans.OrderBy(p => p.Student.User.FullName, TurkishText.Comparer))
        {
            var days = plan.Days.OrderBy(d => d.WorkDate).ToList();
            var weight = days.Sum(d => PlanRules.Weight(d.Shift));
            var hours = days.Sum(d => PlanRules.Hours(d.Shift, rules));
            var halfCount = days.Count(d => d.Shift != WorkShift.Full);
            var monthTitle = new DateOnly(plan.Year, plan.Month, 1).ToString("MMMM yyyy");

            var conflicts = days.Where(d => d.HasLessonConflict).Select(d => $"{d.WorkDate:d MMMM} ({PlanRules.ShiftName(d.Shift).ToLower()})").ToList();
            var note = conflicts.Count == 0 ? "Ders çakışması yok" : "Dersli gün: " + string.Join(", ", conflicts);
            if (plan.StudentNote != null) note += " · Öğrenci açıklaması: " + plan.StudentNote;
            var unit = days.FirstOrDefault()?.Unit;
            if (unit != null)
            {
                note += $" · Birim: {unit.Name} (günlük kontenjan {unit.DailyQuota})";
                var over = days.Where(d => holding.Any(h => h.UnitId == d.UnitId && h.WorkDate == d.WorkDate && h.Count > d.Unit.DailyQuota)).ToList();
                if (over.Count > 0) note += " · Kontenjanı aşan gün: " + string.Join(", ", over.Select(d => d.WorkDate.ToString("d MMMM")));
            }
            if (plan.Status == ApprovalStatus.Rejected && plan.RejectReason != null) note += " · Ret gerekçesi: " + plan.RejectReason;

            rows.Add(new ApprovalRow
            {
                Ids = new List<int> { plan.Id },
                StudentName = plan.Student.User.FullName,
                Department = plan.Student.Department.Name,
                Title = $"{monthTitle} planı · {weight:0.#} gün" + (halfCount > 0 ? $" ({halfCount} yarım)" : "") + $" · {hours:0.#} saat",
                Note = note,
                Status = plan.Status,
                CanUndo = days.All(d => d.Attendance == null),   // girişi olan planın kararı geri alınamaz
                IsExpired = plan.Status == ApprovalStatus.Pending && days.Count > 0 && days.Max(d => d.WorkDate) < today,
                NeedsReason = true,
                PlanWeeks = WeekLines(days)
            });
        }
        return rows;
    }

    // Planın günleri hafta hafta: "2 – 6 Kasım haftası: Salı (tam gün), Perşembe (öğleden sonra, dersli)"
    private static List<string> WeekLines(List<PlanDay> days)
    {
        var lines = new List<string>();
        foreach (var week in days.GroupBy(d => WorkDayRules.StartOfWeek(d.WorkDate)))
        {
            var items = new List<string>();
            foreach (var day in week)
            {
                var detail = PlanRules.ShiftName(day.Shift).ToLower() + (day.HasLessonConflict ? ", dersli" : "");
                items.Add($"{day.WorkDate:dddd} ({detail})");
            }
            lines.Add($"{DateText.WeekTitle(week.Key)}: {string.Join(", ", items)}");
        }
        return lines;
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
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var rows = new List<ApprovalRow>();
        foreach (var request in requests)
        {
            var title = $"{DateText.Range(request.StartDate, request.EndDate)} · {request.DurationDays:0.#} gün";
            if (request.StartDate == today && request.EndDate == today) title += " (bugün)";
            var note = "Gerekçe: " + request.Reason;
            if (request.Description != null) note += " · Açıklama: " + request.Description;

            rows.Add(new ApprovalRow
            {
                Ids = new List<int> { request.Id },
                StudentName = request.Student.User.FullName,
                Department = request.Student.Department.Name,
                TypeLabel = LeaveRules.TypeName(request.Type),
                RequestType = request.Type,
                Title = title,
                Note = note,
                LeaveWarning = await LeaveWarningAsync(request, rules),
                HasAttachment = request.AttachmentPath != null,
                Status = request.Status,
                CanUndo = true
            });
        }
        return rows;
    }

    // Bekleyen izin/mazeret onaylanırsa kalan hak ne olur: aşıyorsa ya da uyarı eşiğine iniyorsa yazılır (sadece uyarı)
    private async Task<string?> LeaveWarningAsync(AbsenceRequest request, WorkDayRules rules)
    {
        if (request.Status != ApprovalStatus.Pending || request.Type == RequestType.HealthReport) return null;
        var summary = await LeaveData.SummaryAsync(_db, request.StudentId, rules);
        var after = summary.Remaining - request.DurationDays;
        if (after < 0) return $"İzin hakkını aşıyor: kalan {summary.Remaining:0.#} gün, bu talep {request.DurationDays:0.#} gün.";
        if (after <= rules.LeaveWarningDays) return $"Onaylanırsa kalan izin hakkı {after:0.#} gün olur.";
        return null;
    }
}
