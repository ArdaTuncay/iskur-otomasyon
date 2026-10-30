using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencinin onaylı plan günleri (bugüne kadar, en yeni önce) ve her günün devam durumu. Ay verilmezse güncel katılım
// dönemindeki son 40 gün; ay verilirse o ayın günleri (geçmiş yıllar dahil, gereksinim §2.4 ve §6.5).
// Fakülte Yönetimi'nin düzeltme sayfası ve öğrencinin "Devam kayıtlarım" sayfası kullanır. Durumlar AbsenceRules ile aynı:
// giriş yoksa tatil, onaylı talep ya da plan onayından önceki gün devamsızlık değildir.
public static class AttendanceDays
{
    private const int MaxDays = 40;

    public static async Task<List<AttendanceDayRow>> LoadAsync(AppDbContext db, int studentId, DateOnly? month = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var period = await db.ProgramPeriods.Where(p => p.StudentId == studentId)
            .OrderByDescending(p => p.StartDate).FirstOrDefaultAsync();
        var from = period?.StartDate ?? DateOnly.MinValue;
        var to = today;
        if (month != null)
        {
            from = month.Value;
            var monthEnd = month.Value.AddMonths(1).AddDays(-1);
            if (monthEnd < today) to = monthEnd;
        }

        var days = await PlanDayQueries.Approved(db).Include(d => d.MonthlyPlan).Include(d => d.Attendance)
            .Where(d => d.MonthlyPlan.StudentId == studentId && d.WorkDate >= from && d.WorkDate <= to)
            .OrderByDescending(d => d.WorkDate).Take(MaxDays).ToListAsync();
        var holidays = await db.Holidays.ToListAsync();
        var approvedRequests = await db.AbsenceRequests
            .Where(r => r.StudentId == studentId && r.Status == ApprovalStatus.Approved).ToListAsync();
        var correctedIds = await db.AttendanceCorrections
            .Where(c => c.Attendance.PlanDay.MonthlyPlan.StudentId == studentId)
            .Select(c => c.Attendance.PlanDayId).ToListAsync();

        var rows = new List<AttendanceDayRow>();
        foreach (var day in days)
        {
            var row = new AttendanceDayRow
            {
                PlanDayId = day.Id,
                DateText = day.WorkDate.ToString("d MMMM dddd"),
                Shift = PlanRules.ShiftName(day.Shift),
                IsCorrected = correctedIds.Contains(day.Id)
            };
            var attendance = day.Attendance;
            if (attendance != null)
            {
                row.CheckIn = attendance.CheckInAt.ToLocalTime().ToString("HH:mm");
                row.CheckOut = attendance.CheckOutAt?.ToLocalTime().ToString("HH:mm") ?? "—";
                if (attendance.CheckOutAt != null) row.Status = attendance.IsLate ? "Tamamladı (geç)" : "Tamamladı";
                else Set(row, "Çıkış yok", "chip--warning");
            }
            else if (WorkDayRules.FindHoliday(day.WorkDate, holidays) != null) row.Status = "Tatil";
            else if (approvedRequests.Any(r => r.StartDate <= day.WorkDate && day.WorkDate <= r.EndDate)) Set(row, "İzinli", "chip--success");
            else if (day.WorkDate == today) Set(row, "Bekleniyor", "chip--warning");
            else if (day.MonthlyPlan.DecidedAt != null && day.WorkDate < DateOnly.FromDateTime(day.MonthlyPlan.DecidedAt.Value.ToLocalTime())) row.Status = "Plan onayından önce";
            else Set(row, "Gelmedi", "chip--error");
            rows.Add(row);
        }
        return rows;
    }

    // Ay seçicinin seçenekleri: onaylı planı olan bu ay ve önceki aylar (ayın 1'i), en yeni önce
    public static async Task<List<DateOnly>> MonthsAsync(AppDbContext db, int studentId)
    {
        var now = DateTime.Now;
        var thisMonth = new DateOnly(now.Year, now.Month, 1);
        var plans = await db.MonthlyPlans.Where(p => p.StudentId == studentId && p.Status == ApprovalStatus.Approved)
            .Select(p => new { p.Year, p.Month }).ToListAsync();
        return plans.Select(p => new DateOnly(p.Year, p.Month, 1)).Where(m => m <= thisMonth).OrderByDescending(m => m).ToList();
    }

    // Adresteki "yyyy-MM" seçimi; boşsa ya da seçeneklerde yoksa ay seçilmemiş sayılır
    public static DateOnly? ParseMonth(string? text, List<DateOnly> months)
    {
        if (!DateOnly.TryParseExact(text + "-01", "yyyy-MM-dd", out var month)) return null;
        return months.Contains(month) ? month : null;
    }

    private static void Set(AttendanceDayRow row, string status, string chipClass)
    {
        row.Status = status;
        row.ChipClass = chipClass;
    }
}
