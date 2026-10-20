using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// İzin hakkı için veritabanı okumaları: talebin süresi (öğrencinin plan günlerinden) ve güncel katılım dönemindeki talepler.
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
        return LeaveRules.Summarize(await PeriodRequestsAsync(db, studentId), rules);
    }
}
