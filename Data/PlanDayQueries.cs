using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Plan günü sorguları tek yerde. Onaylı günler: QR, devam, devamsızlık, raporlar ve hatırlatmalar bunlara bakar.
// Yer tutan günler: gönderilmiş (bekleyen) ve onaylı planların günleri, birim kontenjanını doldurur; reddedilen plan yer tutmaz.
public static class PlanDayQueries
{
    public static IQueryable<PlanDay> Approved(AppDbContext db)
    {
        return db.PlanDays.Where(d => d.MonthlyPlan.Status == ApprovalStatus.Approved);
    }

    public static IQueryable<PlanDay> Holding(AppDbContext db)
    {
        return db.PlanDays.Where(d => d.MonthlyPlan.Status != ApprovalStatus.Rejected);
    }

    // Bu haftanın (Pzt–Paz) onaylı günleri; öğrenci listeleri ve detay paneli "çalışma günleri" için kullanır
    public static Task<List<PlanDay>> ApprovedThisWeekAsync(AppDbContext db, DateOnly monday)
    {
        var sunday = monday.AddDays(6);
        return Approved(db).Include(d => d.MonthlyPlan)
            .Where(d => d.WorkDate >= monday && d.WorkDate <= sunday)
            .OrderBy(d => d.WorkDate)
            .ToListAsync();
    }
}
