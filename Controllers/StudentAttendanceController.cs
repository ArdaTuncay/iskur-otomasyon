using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin "Devam kayıtlarım" sayfası (/Student/Attendance). Tasarımda yok (gereksinim §5): katılım dönemindeki
// devamsızlık ve uyarı, onaylı plan günlerinin giriş/çıkışı ve durumu. Öğrenci giriş yapan kullanıcıdan bulunur.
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
        return View(model);
    }
}
