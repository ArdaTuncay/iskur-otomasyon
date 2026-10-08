using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin gelecek hafta için çalışma günü seçtiği sayfa (/Student/Selection).
// Student sayfaları 150 satırı geçmesin diye StudentController'dan ayrıldı. Kurallar WorkDayRules'tadır.
[Authorize(Roles = "Student")]
[Route("Student/Selection")]
public class StudentSelectionController : Controller
{
    private readonly AppDbContext _db;

    public StudentSelectionController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var week = await LoadWeekAsync(student);
        var model = new StudentSelectionViewModel
        {
            Monday = week.Monday,
            WorkHours = $"{week.Rules.WorkStart:HH:mm}–{week.Rules.WorkEnd:HH:mm}",
            MinDays = week.Rules.MinDaysPerWeek,
            MaxDays = week.Rules.MaxDaysPerWeek,
            Days = week.Days,
            // TempData: bir yönlendirmeden sonra sadece bir kez okunabilen mesaj kutusu
            Saved = TempData["Saved"] != null,
            ErrorMessage = TempData["Error"] as string
        };
        return View(model);
    }

    // Seçimi Onaya Gönder. Kurallar burada, sunucuda yeniden kontrol edilir.
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(List<DateOnly>? selectedDates)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();
        var requested = (selectedDates ?? new List<DateOnly>()).Distinct().ToList();

        // Transaction: işlemin hepsi birlikte kaydedilir ya da hiçbiri. Hata olursa (return) otomatik geri alınır.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Birimin satırı kilitlenir. Aynı birimden iki öğrenci aynı anda gönderirse ikincisi birincisi bitene kadar
        // bekler, sonra güncel kontenjanı görür; böylece son yer iki kişiye birden verilmez.
        await _db.Units.FromSqlInterpolated($"SELECT * FROM Units WITH (UPDLOCK) WHERE Id = {student.UnitId}").ToListAsync();

        var week = await LoadWeekAsync(student);
        var error = week.Rules.ValidateSelection(requested, week.Days, DateOnly.FromDateTime(DateTime.Now));
        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToAction("Index");
        }

        ApplyChanges(student, week, requested);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Saved"] = true;
        return RedirectToAction("Index");
    }

    // Sayfayı göstermek ve kaydı doğrulamak için aynı veriler gerekir; tek yerde toplanır
    private class WeekData
    {
        public WorkDayRules Rules { get; set; } = null!;
        public Term Term { get; set; } = null!;
        public DateOnly Monday { get; set; }
        public List<SelectionDay> Days { get; set; } = new();
        public List<WorkDaySelection> OwnSelections { get; set; } = new();
    }

    private async Task<Student?> GetStudentAsync()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return await _db.Students.Include(s => s.Unit).FirstOrDefaultAsync(s => s.UserId == userId);
    }

    // Gösterilen hafta: gelecek haftanın Pazartesi–Cuma günleri (bu hafta zaten belli)
    private async Task<WeekData> LoadWeekAsync(Student student)
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var term = await _db.Terms.FirstAsync(t => t.IsActive);
        var monday = WorkDayRules.StartOfWeek(DateOnly.FromDateTime(DateTime.Now)).AddDays(7);
        var friday = monday.AddDays(4);

        var lessons = await _db.Lessons.Where(l => l.StudentId == student.Id && l.TermId == term.Id).ToListAsync();
        var holidays = await _db.Holidays.Where(h => h.TermId == term.Id).ToListAsync();
        var ownSelections = await _db.WorkDaySelections
            .Where(s => s.StudentId == student.Id && s.WorkDate >= monday && s.WorkDate <= friday)
            .ToListAsync();

        // Aynı birimdeki diğer öğrencilerin bekleyen ve onaylı seçimleri kontenjanı doldurur
        var othersSelections = await _db.WorkDaySelections
            .Where(s => s.UnitId == student.UnitId && s.StudentId != student.Id)
            .Where(s => s.WorkDate >= monday && s.WorkDate <= friday)
            .Where(s => s.Status == ApprovalStatus.Pending || s.Status == ApprovalStatus.Approved)
            .ToListAsync();

        var days = new List<SelectionDay>();
        for (var i = 0; i < 5; i++)
        {
            var date = monday.AddDays(i);
            var own = ownSelections.FirstOrDefault(s => s.WorkDate == date);
            var othersCount = othersSelections.Count(s => s.WorkDate == date);
            var status = rules.GetDayStatus(date, lessons, holidays, own, othersCount, student.Unit.DailyQuota);

            days.Add(new SelectionDay
            {
                Date = date,
                Lessons = lessons.Where(l => l.DayOfWeek == date.DayOfWeek).ToList(),
                Status = status,
                IsChecked = status == SelectionDayStatus.Approved ||
                            (status == SelectionDayStatus.Open && own?.Status == ApprovalStatus.Pending),
                HolidayName = WorkDayRules.FindHoliday(date, holidays)?.Name
            });
        }
        return new WeekData { Rules = rules, Term = term, Monday = monday, Days = days, OwnSelections = ownSelections };
    }

    // Seçimi veritabanına yansıtır: yeni gün eklenir, reddedilen gün yeniden bekliyora döner,
    // işaretini kaldırdığı bekleyen gün silinir. Onaylı günlere dokunulmaz.
    private void ApplyChanges(Student student, WeekData week, List<DateOnly> requested)
    {
        foreach (var day in week.Days)
        {
            var own = week.OwnSelections.FirstOrDefault(s => s.WorkDate == day.Date);
            if (own?.Status == ApprovalStatus.Approved) continue;

            var wanted = requested.Contains(day.Date);
            if (wanted && own == null)
            {
                _db.WorkDaySelections.Add(new WorkDaySelection
                {
                    StudentId = student.Id,
                    TermId = week.Term.Id,
                    UnitId = student.UnitId,
                    WorkDate = day.Date
                });
            }
            else if (wanted && own != null && own.Status == ApprovalStatus.Rejected)
            {
                // Yeni satır açılmaz (aynı öğrenci + tarih tek satır olabilir), eski satır yeniden bekliyora döner
                own.Status = ApprovalStatus.Pending;
                own.UnitId = student.UnitId;
                own.CreatedAt = DateTime.UtcNow;
                own.DecidedByUserId = null;
                own.DecidedAt = null;
            }
            else if (!wanted && own != null && own.Status == ApprovalStatus.Pending)
            {
                _db.WorkDaySelections.Remove(own);
            }
        }
    }
}
