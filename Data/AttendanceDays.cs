using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencinin güncel katılım dönemindeki onaylı plan günleri (bugüne kadar, en yeni önce) ve her günün devam durumu.
// Fakülte Yönetimi'nin düzeltme sayfası ve öğrencinin "Devam kayıtlarım" sayfası kullanır. Durumlar AbsenceRules ile aynı:
// giriş yoksa tatil, onaylı talep ya da plan onayından önceki gün devamsızlık değildir.
public static class AttendanceDays
{
    private const int MaxDays = 40;

    public static async Task<List<AttendanceDayRow>> LoadAsync(AppDbContext db, int studentId)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var period = await db.ProgramPeriods.Where(p => p.StudentId == studentId)
            .OrderByDescending(p => p.StartDate).FirstOrDefaultAsync();
        var from = period?.StartDate ?? DateOnly.MinValue;

        var days = await PlanDayQueries.Approved(db).Include(d => d.MonthlyPlan).Include(d => d.Attendance)
            .Where(d => d.MonthlyPlan.StudentId == studentId && d.WorkDate >= from && d.WorkDate <= today)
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

    private static void Set(AttendanceDayRow row, string status, string chipClass)
    {
        row.Status = status;
        row.ChipClass = chipClass;
    }
}
