using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin "Devam kayıtlarım" sayfası (/Student/Attendance). Tasarımda yok (gereksinim §5): katılım dönemindeki
// planlanan ve gerçekleşen gün/saat, devamsızlık ve uyarı, onaylı plan günlerinin giriş/çıkışı ve durumu. Öğrenci giriş yapan kullanıcıdan bulunur.
// Pasif öğrenci de geçmişini görebilir.
[Authorize(Roles = "Student")]
[Route("Student/Attendance")]
public class StudentAttendanceController : Controller
{
    private readonly AppDbContext _db;

    public StudentAttendanceController(AppDbContext db)
    {
        _db = db;
    }

    // month: ay seçici ("yyyy-MM", geçmiş aylar ve yıllar dahil, gereksinim §2.4); boşsa güncel katılım dönemi
    [HttpGet("")]
    public async Task<IActionResult> Index(string? month)
    {
        var userId = CurrentUser.Id(User);
        var student = await _db.Students.FirstOrDefaultAsync(s => s.UserId == userId);
        if (student == null) return Forbid();

        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var months = await AttendanceDays.MonthsAsync(_db, student.Id);
        var selected = AttendanceDays.ParseMonth(month, months);
        var model = new StudentAttendanceViewModel
        {
            Months = months,
            Month = selected,
            Days = await AttendanceDays.LoadAsync(_db, student.Id, selected)
        };
        if (selected == null)
        {
            // Katılım dönemi: devamsızlık sınırı ve uyarı (Genel Bakış ve Öğrenciler ile aynı hesap)
            var standing = (await StudentStandings.LoadAsync(_db, new List<int> { student.Id }, rules))[student.Id];
            model.Absences = $"{standing.Absences:0.#} / {standing.AbsenceLimit} gün";
            model.Warning = standing.Warning;
            model.WarningChip = standing.ChipClass;
        }
        await FillTotalsAsync(model, student.Id, rules);
        return View(model);
    }

    // Seçilen ayın ya da katılım döneminin onaylı plan günleri: planlanan (vardiya saati) ve gerçekleşen (çıkışı yapılmış,
    // kaydın saati). Ay seçildiyse o ayın devamsızlığı da burada sayılır (AbsenceRules, Genel Bakış ile aynı kural).
    private async Task FillTotalsAsync(StudentAttendanceViewModel model, int studentId, WorkDayRules rules)
    {
        var from = model.Month ?? DateOnly.MinValue;
        var to = model.Month?.AddMonths(1).AddDays(-1) ?? DateOnly.MaxValue;
        if (model.Month == null)
        {
            var period = await _db.ProgramPeriods.Where(p => p.StudentId == studentId).OrderByDescending(p => p.StartDate).FirstOrDefaultAsync();
            from = period?.StartDate ?? DateOnly.MinValue;
        }
        var days = await PlanDayQueries.Approved(_db).Include(d => d.MonthlyPlan).Include(d => d.Attendance)
            .Where(d => d.MonthlyPlan.StudentId == studentId && d.WorkDate >= from && d.WorkDate <= to).ToListAsync();
        if (model.Month != null)
        {
            var holidays = await _db.Holidays.ToListAsync();
            var requests = await _db.AbsenceRequests.Where(r => r.StudentId == studentId && r.Status == ApprovalStatus.Approved).ToListAsync();
            model.Absences = $"{AbsenceRules.CountAbsences(days, holidays, requests, DateOnly.FromDateTime(DateTime.Now)):0.#} gün";
        }

        decimal plannedDays = 0, plannedHours = 0, actualDays = 0, actualHours = 0;
        foreach (var day in days)
        {
            plannedDays += PlanRules.Weight(day.Shift);
            plannedHours += PlanRules.Hours(day.Shift, rules);
            if (day.Attendance?.CheckOutAt == null) continue;
            actualDays += PlanRules.Weight(day.Shift);
            actualHours += day.Attendance.Hours ?? 0;
        }
        model.Planned = $"{plannedDays:0.#} gün · {plannedHours:0.#} saat";
        model.Actual = $"{actualDays:0.#} gün · {actualHours:0.#} saat";
    }
}
