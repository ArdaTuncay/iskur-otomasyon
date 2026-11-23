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
            model.Absences = $"{standing.Absences} / {standing.AbsenceLimit} gün";
            model.Warning = standing.Warning;
            model.WarningChip = standing.ChipClass;
        }
        await FillTotalsAsync(model, student.Id, rules);
        return View(model);
    }

    // Seçilen ayın ya da katılım döneminin onaylı plan günleri: planlanan (gün × günlük saat) ve gerçekleşen (çıkışı yapılmış,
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
            var leaveDates = await LeaveData.Active(_db).Where(l => l.StudentId == studentId).Select(l => l.Date).ToListAsync();
            model.Absences = $"{AbsenceRules.CountAbsences(days, holidays, leaveDates, DateOnly.FromDateTime(DateTime.Now))} gün";
        }

        var plannedHours = days.Count * PlanRules.Hours(rules);
        var worked = days.Where(d => d.Attendance?.CheckOutAt != null).ToList();
        var actualHours = worked.Sum(d => d.Attendance!.Hours ?? 0);
        model.Planned = $"{days.Count} gün · {plannedHours:0.#} saat";
        model.Actual = $"{worked.Count} gün · {actualHours:0.#} saat";
    }
}
