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

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var userId = CurrentUser.Id(User);
        var student = await _db.Students.FirstOrDefaultAsync(s => s.UserId == userId);
        if (student == null) return Forbid();

        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var standing = (await StudentStandings.LoadAsync(_db, new List<int> { student.Id }, rules))[student.Id];
        var model = new StudentAttendanceViewModel
        {
            Absences = $"{standing.Absences:0.#} / {standing.AbsenceLimit} gün",
            Warning = standing.Warning,
            WarningChip = standing.ChipClass,
            Days = await AttendanceDays.LoadAsync(_db, student.Id)
        };
        await FillTotalsAsync(model, student.Id, rules);
        return View(model);
    }

    // Katılım dönemindeki onaylı plan günleri: planlanan (vardiya saati) ve gerçekleşen (çıkışı yapılmış, kaydın saati)
    private async Task FillTotalsAsync(StudentAttendanceViewModel model, int studentId, WorkDayRules rules)
    {
        var period = await _db.ProgramPeriods.Where(p => p.StudentId == studentId).OrderByDescending(p => p.StartDate).FirstOrDefaultAsync();
        var from = period?.StartDate ?? DateOnly.MinValue;
        var days = await PlanDayQueries.Approved(_db).Include(d => d.Attendance)
            .Where(d => d.MonthlyPlan.StudentId == studentId && d.WorkDate >= from).ToListAsync();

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
