using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// İzinler için veritabanı okumaları: geri alınmamış izinler, öğrencinin güncel katılım dönemindeki izinleri ve izin hakkı
// özeti. Hesabın kendisi LeaveRules'ta.
public static class LeaveData
{
    // Geri alınmamış izinler (devamsızlık, takvim ve raporlar bunları sayar)
    public static IQueryable<Leave> Active(AppDbContext db)
    {
        return db.Leaves.Where(l => l.CancelledAt == null);
    }

    // İzin hakkı katılım dönemi başınadır: öğrencinin en son dönemi içindeki izinler (geri alınanlar dahil)
    public static async Task<List<Leave>> PeriodLeavesAsync(AppDbContext db, int studentId, ProgramPeriod? period)
    {
        var query = db.Leaves.Where(l => l.StudentId == studentId);
        if (period != null)
        {
            query = query.Where(l => l.Date >= period.StartDate);
            if (period.EndDate != null) query = query.Where(l => l.Date <= period.EndDate);
        }
        return await query.ToListAsync();
    }

    public static async Task<LeaveSummary> SummaryAsync(AppDbContext db, int studentId, WorkDayRules rules)
    {
        var period = await db.ProgramPeriods.Where(p => p.StudentId == studentId)
            .OrderByDescending(p => p.StartDate).FirstOrDefaultAsync();
        var allowance = LeaveRules.Allowance(period, await db.Terms.ToListAsync(), rules);   // 6 ya da 10 gün
        return LeaveRules.Summarize(await PeriodLeavesAsync(db, studentId, period), allowance, rules);
    }

    // Çalışma Planı'ndaki gün kartı: gün onaylı planda değilse null. Blocked, düğmenin neden pasif olduğunu yazar.
    public static async Task<LeaveDayCard?> DayCardAsync(AppDbContext db, int studentId, DateOnly date, WorkDayRules rules, DateOnly today)
    {
        var planDay = await PlanDayQueries.Approved(db).Include(d => d.Attendance)
            .FirstOrDefaultAsync(d => d.MonthlyPlan.StudentId == studentId && d.WorkDate == date);
        if (planDay == null) return null;

        var activeLeaves = await Active(db).Where(l => l.StudentId == studentId).ToListAsync();
        var leave = activeLeaves.FirstOrDefault(l => l.Date == date);
        var (start, end) = PlanRules.Times(planDay.Shift, rules);
        var card = new LeaveDayCard
        {
            Date = date,
            Title = date.ToString("d MMMM dddd"),
            ShiftText = $"{PlanRules.ShiftName(planDay.Shift)} · {start:HH:mm}–{end:HH:mm}",
            Days = PlanRules.Weight(planDay.Shift),
            IsLeave = leave != null,
            Leave = await SummaryAsync(db, studentId, rules)
        };
        if (leave != null) card.Blocked = LeaveRules.CanCancel(leave, today);
        else
        {
            var monthDays = await PlanDayQueries.Approved(db).Include(d => d.Attendance)
                .Where(d => d.MonthlyPlan.StudentId == studentId && d.WorkDate.Year == date.Year && d.WorkDate.Month == date.Month).ToListAsync();
            card.Blocked = LeaveRules.CanTake(planDay, monthDays, await db.Holidays.ToListAsync(), activeLeaves, card.Leave, today);
        }
        return card;
    }

    // İzinler listesi: bütün izinler (geçmiş yıllar ve geri alınanlar dahil), en yeni tarih önce
    public static async Task<List<LeaveRow>> RowsAsync(AppDbContext db, int studentId)
    {
        var leaves = await db.Leaves.Where(l => l.StudentId == studentId)
            .OrderByDescending(l => l.Date).ThenByDescending(l => l.Id).ToListAsync();
        var rows = new List<LeaveRow>();
        foreach (var leave in leaves)
        {
            var row = new LeaveRow
            {
                DateText = leave.Date.ToString("d MMMM yyyy dddd"),
                Days = $"{leave.Days:0.#} gün",
                TakenText = $"Alındı {leave.CreatedAt.ToLocalTime():d MMM yyyy}",
                StatusLabel = "İzinli",
                ChipClass = "chip--success"
            };
            if (leave.CancelledAt != null)
            {
                row.TakenText += $" · Geri alındı {leave.CancelledAt.Value.ToLocalTime():d MMM yyyy}";
                row.StatusLabel = "Geri alındı";
                row.ChipClass = "chip--muted";
            }
            rows.Add(row);
        }
        return rows;
    }
}
