using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// İŞKUR boyunca sayılan çalışma günü (140 sınırı Ayarlar'dan, 19 Kasım) için veritabanı okuması; hesap ProgramDayRules'ta.
// Çalışma Planı (öğrenci), plan gönderimi, personelin plan düzenlemesi ve öğrenci detay paneli kullanır.
public static class ProgramDays
{
    // exceptPlanId: gönderilen ya da düzenlenen planın kendi günleri sayılmaz (yerine formdaki günler gelir)
    public static async Task<decimal> CountAsync(AppDbContext db, int studentId, DateOnly today, int? exceptPlanId = null)
    {
        var days = await PlanDayQueries.Holding(db).Include(d => d.Attendance)
            .Where(d => d.MonthlyPlan.StudentId == studentId && d.MonthlyPlanId != exceptPlanId)
            .ToListAsync();
        var leaveDates = await LeaveData.Active(db).Where(l => l.StudentId == studentId && l.Date >= today).Select(l => l.Date).ToListAsync();
        return ProgramDayRules.Count(days, leaveDates, today);
    }

    // Ekrandaki satır: "kalan 120 / 140 gün"
    public static async Task<string> RemainingTextAsync(AppDbContext db, int studentId, DateOnly today, WorkDayRules rules)
    {
        var used = await CountAsync(db, studentId, today);
        return $"kalan {Math.Max(0, rules.ProgramMaxDays - used):0.#} / {rules.ProgramMaxDays} gün";
    }
}
