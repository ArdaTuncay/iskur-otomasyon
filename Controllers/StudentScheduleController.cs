using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin Ders Programı sayfası (/Student/Schedule): aktif dönemdeki dersleri gün gün gösterir.
// "Yoğun gün" kuralı WorkDayRules.HasLessonConflict'tir (Gün Seçimi ve Ana Sayfa ile aynı).
[Authorize(Roles = "Student")]
[Route("Student/Schedule")]
public class StudentScheduleController : Controller
{
    private readonly AppDbContext _db;

    public StudentScheduleController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        // Öğrenci giriş yapan kullanıcıdan bulunur: sadece kendi programını görebilir
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var student = await _db.Students.Include(s => s.Department).FirstOrDefaultAsync(s => s.UserId == userId);
        if (student == null) return Forbid();

        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var term = await _db.Terms.FirstOrDefaultAsync(t => t.IsActive);
        var lessons = await _db.Lessons.Where(l => l.StudentId == student.Id && l.Term.IsActive).ToListAsync();

        var model = new StudentScheduleViewModel
        {
            TermName = term?.Name ?? "",
            Department = student.Department.Name,
            WorkHours = $"{rules.WorkStart:HH:mm}–{rules.WorkEnd:HH:mm}"
        };

        // Pazartesi–Cuma; gün adları bu haftanın tarihlerinden alınır (Türkçe)
        var monday = WorkDayRules.StartOfWeek(DateOnly.FromDateTime(DateTime.Now));
        for (var i = 0; i < 5; i++)
        {
            var date = monday.AddDays(i);
            var lessonsOfTheDay = lessons.Where(l => l.DayOfWeek == date.DayOfWeek).OrderBy(l => l.StartTime).ToList();

            // O günün toplam ders saati: "7 saat", "1,5 saat"
            double totalMinutes = 0;
            foreach (var lesson in lessonsOfTheDay)
            {
                totalMinutes += (lesson.EndTime - lesson.StartTime).TotalMinutes;
            }

            var day = new ScheduleDay
            {
                DayName = date.ToString("dddd"),
                IsBusy = rules.HasLessonConflict(lessonsOfTheDay),
                HoursText = lessonsOfTheDay.Count == 0 ? "Ders yok" : $"{totalMinutes / 60:0.#} saat"
            };
            foreach (var lesson in lessonsOfTheDay)
            {
                day.Lessons.Add(new ScheduleLesson { TimeText = $"{lesson.StartTime:HH:mm}–{lesson.EndTime:HH:mm}", Title = lesson.Title });
            }
            model.Days.Add(day);
        }
        return View(model);
    }
}
