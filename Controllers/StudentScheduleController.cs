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
// "Ders programını yükle" CSV dosyasıyla aktif dönemin derslerini baştan yazar (okuma kuralları ScheduleCsv'de).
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
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var term = await _db.Terms.FirstOrDefaultAsync(t => t.IsActive);
        var lessons = await _db.Lessons.Where(l => l.StudentId == student.Id && l.Term.IsActive).ToListAsync();

        var model = new StudentScheduleViewModel
        {
            TermName = term?.Name ?? "",
            Department = student.Department.Name,
            WorkHours = $"{rules.WorkStart:HH:mm}–{rules.WorkEnd:HH:mm}",
            UploadMessage = TempData["ScheduleSaved"] as string,   // TempData: yönlendirmeden sonra bir kez okunan mesaj
            UploadError = TempData["ScheduleError"] as string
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

    // "Ders programını yükle": dosya geçerliyse öğrencinin aktif dönemdeki bütün dersleri silinir, dosyadakiler eklenir.
    // Mevcut gün seçimlerine dokunulmaz; yeni program sadece bundan sonraki seçimlerde kullanılır.
    [HttpPost("Upload")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile? file)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var rows = new List<ScheduleCsv.Row>();
        string? error = null;
        if (file == null || file.Length == 0) error = "Bir CSV dosyası seçin.";
        else if (Path.GetExtension(file.FileName).ToLowerInvariant() != ".csv") error = "Dosya CSV olmalı (Excel'de \"Farklı kaydet > CSV\").";
        else if (file.Length > ScheduleCsv.MaxBytes) error = "Dosya en fazla 100 KB olabilir.";
        else
        {
            using var memory = new MemoryStream();
            await file.CopyToAsync(memory);
            error = ScheduleCsv.Parse(ScheduleCsv.Decode(memory.ToArray()), rows);
        }
        if (error != null)
        {
            TempData["ScheduleError"] = error + " Ders programı değişmedi.";
            return RedirectToAction("Index");
        }

        var term = await _db.Terms.FirstAsync(t => t.IsActive);
        var oldLessons = await _db.Lessons.Where(l => l.StudentId == student.Id && l.TermId == term.Id).ToListAsync();
        _db.Lessons.RemoveRange(oldLessons);
        foreach (var row in rows)
        {
            _db.Lessons.Add(new Lesson
            {
                StudentId = student.Id,
                TermId = term.Id,
                DayOfWeek = row.Day,
                StartTime = row.Start,
                EndTime = row.End,
                Title = row.Title
            });
        }
        await _db.SaveChangesAsync();   // silme ve ekleme tek SaveChanges'ta: ya hepsi olur ya hiçbiri

        TempData["ScheduleSaved"] = $"Ders programı güncellendi ({rows.Count} ders).";
        return RedirectToAction("Index");
    }

    // Öğrenci giriş yapan kullanıcıdan bulunur: sadece kendi programını görür ve yükler
    private async Task<Student?> GetStudentAsync()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return await _db.Students.Include(s => s.Department).FirstOrDefaultAsync(s => s.UserId == userId);
    }
}
