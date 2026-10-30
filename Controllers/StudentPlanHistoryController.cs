using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin geçmiş aylardaki planları (Çalışma Planı > Geçmiş, /Student/Selection/History). Gereksinim §2.4: öğrenci
// kendisine ait geçmiş ay ve yılların kayıtlarını inceler. Liste bu aydan önceki bütün planlardır; bir ay seçilince o ayın
// takvimi Çalışma Planı sayfasının görünümüyle salt okunur açılır. Pasif öğrenci de geçmişini görür.
[Authorize(Roles = "Student")]
[Route("Student/Selection/History")]
public class StudentPlanHistoryController : Controller
{
    private readonly AppDbContext _db;

    public StudentPlanHistoryController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var thisMonth = ThisMonth();
        var plans = await _db.MonthlyPlans.Include(p => p.Days)
            .Where(p => p.StudentId == student.Id && (p.Year < thisMonth.Year || (p.Year == thisMonth.Year && p.Month < thisMonth.Month)))
            .OrderByDescending(p => p.Year).ThenByDescending(p => p.Month)
            .ToListAsync();

        var rows = new List<PlanHistoryRow>();
        foreach (var plan in plans)
        {
            var status = LeaveRules.StatusChip(plan.Status);   // Bekliyor / Onaylandı / Reddedildi (talep çipleriyle aynı)
            var days = plan.Days.Sum(d => PlanRules.Weight(d.Shift));
            var hours = plan.Days.Sum(d => PlanRules.Hours(d.Shift, rules));
            rows.Add(new PlanHistoryRow
            {
                Year = plan.Year,
                Month = plan.Month,
                Title = new DateOnly(plan.Year, plan.Month, 1).ToString("MMMM yyyy"),
                Summary = $"{days:0.#} gün · {hours:0.#} saat",
                StatusLabel = status.Label,
                ChipClass = status.ChipClass
            });
        }
        SetNavTab();
        return View(rows);
    }

    // Geçmiş bir ayın takvimi; plan yoksa ya da ay geçmiş değilse listeye döner (bu ay ve gelecek ay Çalışma Planı'nda)
    [HttpGet("{year:int}/{month:int}")]
    public async Task<IActionResult> Month(int year, int month)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();
        var plan = await _db.MonthlyPlans.Include(p => p.Days).ThenInclude(d => d.Unit)
            .FirstOrDefaultAsync(p => p.StudentId == student.Id && p.Year == year && p.Month == month);
        if (plan == null || plan.Days.Count == 0 || new DateOnly(year, month, 1) >= ThisMonth()) return RedirectToAction("Index");

        // Takvim planın birimiyle hazırlanır (öğrencinin birimi sonradan değişmiş ya da kaldırılmış olabilir)
        var today = DateOnly.FromDateTime(DateTime.Now);
        var data = await new PlanMonthLoader(_db).LoadAsync(student, plan.Days[0].Unit, year, month, today);
        var rules = data.Rules;
        var model = new StudentPlanViewModel
        {
            Year = year,
            Month = month,
            MonthTitle = new DateOnly(year, month, 1).ToString("MMMM yyyy"),
            IsPastMonth = true,
            CanEdit = false,
            WorkHours = rules.ShiftHoursText,
            MinDays = rules.MinDaysPerWeek,
            MaxDays = rules.MaxDaysPerWeek,
            Days = data.Days,
            Status = plan.Status,
            RejectReason = plan.RejectReason,
            StudentNote = plan.StudentNote
        };
        SetNavTab();
        return View("~/Views/StudentSelection/Index.cshtml", model);
    }

    // Alt menüde "Günlerim" sekmesi seçili görünür (sayfa Çalışma Planı'nın altında)
    private void SetNavTab()
    {
        ViewData["NavController"] = "StudentSelection";
        ViewData["NavAction"] = "Index";
    }

    private static DateOnly ThisMonth()
    {
        var now = DateTime.Now;
        return new DateOnly(now.Year, now.Month, 1);
    }

    private Task<Student?> GetStudentAsync()
    {
        var userId = CurrentUser.Id(User);
        return _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.UserId == userId);
    }
}
