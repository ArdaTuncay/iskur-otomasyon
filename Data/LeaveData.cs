using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// İzin hakkı için veritabanı okumaları: talebin süresi (öğrencinin plan günlerinden), bekleyen taleplerin güncel süresi
// ve güncel katılım dönemindeki talepler.
// Hesabın kendisi LeaveRules'ta.
public static class LeaveData
{
    // Gönderilmiş ya da onaylı planlardaki günler sayılır; plan henüz yoksa süre 0 olur, onayda yeniden hesaplanır
    public static async Task<decimal> DurationAsync(AppDbContext db, int studentId, DateOnly start, DateOnly end)
    {
        var days = await PlanDayQueries.Holding(db)
            .Where(d => d.MonthlyPlan.StudentId == studentId && d.WorkDate >= start && d.WorkDate <= end)
            .ToListAsync();
        var holidays = await db.Holidays.Where(h => h.StartDate <= end && h.EndDate >= start).ToListAsync();
        return LeaveRules.Duration(start, end, days, holidays);
    }

    // Bekleyen talebin süresi her gösterimde güncel plandan hesaplanır, çünkü plan talepten sonra girilebilir ya da
    // değişebilir. Onaylı ve reddedilen talebin süresi kararda sabitlenmiştir, ona dokunulmaz. Birden çok öğrencinin
    // talepleri için plan günleri ve tatiller tek sorguda okunur.
    public static async Task RefreshPendingAsync(AppDbContext db, List<AbsenceRequest> requests)
    {
        var pending = requests.Where(r => r.Status == ApprovalStatus.Pending).ToList();
        if (pending.Count == 0) return;

        var studentIds = pending.Select(r => r.StudentId).Distinct().ToList();
        var from = pending.Min(r => r.StartDate);
        var to = pending.Max(r => r.EndDate);
        var days = await PlanDayQueries.Holding(db).Include(d => d.MonthlyPlan)
            .Where(d => studentIds.Contains(d.MonthlyPlan.StudentId) && d.WorkDate >= from && d.WorkDate <= to)
            .ToListAsync();
        var holidays = await db.Holidays.Where(h => h.StartDate <= to && h.EndDate >= from).ToListAsync();

        foreach (var request in pending)
        {
            var ownDays = days.Where(d => d.MonthlyPlan.StudentId == request.StudentId).ToList();
            request.DurationDays = LeaveRules.Duration(request.StartDate, request.EndDate, ownDays, holidays);
        }
    }

    // İzin hakkı katılım dönemi başınadır: öğrencinin en son dönemi içinde başlayan talepler
    public static async Task<List<AbsenceRequest>> PeriodRequestsAsync(AppDbContext db, int studentId)
    {
        var period = await db.ProgramPeriods.Where(p => p.StudentId == studentId)
            .OrderByDescending(p => p.StartDate).FirstOrDefaultAsync();

        var query = db.AbsenceRequests.Where(r => r.StudentId == studentId);
        if (period != null)
        {
            query = query.Where(r => r.StartDate >= period.StartDate);
            if (period.EndDate != null) query = query.Where(r => r.StartDate <= period.EndDate);
        }
        return await query.ToListAsync();
    }

    public static async Task<LeaveSummary> SummaryAsync(AppDbContext db, int studentId, WorkDayRules rules)
    {
        var requests = await PeriodRequestsAsync(db, studentId);
        await RefreshPendingAsync(db, requests);
        return LeaveRules.Summarize(requests, rules);
    }
}
