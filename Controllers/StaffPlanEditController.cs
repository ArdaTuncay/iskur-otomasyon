using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Fakülte Yönetimi'nin öğrenci planını değiştirmesi (/Staff/Plans/{öğrenci}/{yıl}/{ay}/Edit). Gereksinim §2.1: çalışma
// günlerini görüntüleme/değiştirebilme. Tasarımda yok: öğrencinin takvimiyle aynı bileşen. Yalnız bekleyen ya da onaylı
// planın yarından sonraki günleri değişir; kurallar (haftalık sınır, tatil, kontenjan) öğrencidekiyle aynıdır, plan girme
// tarihleri aranmaz. Planın durumu ve kararı değişmez; neden zorunludur ve öğrenciye bağlı işlem kaydına yazılır.
[Authorize(Roles = "Staff")]
[Route("Staff/Plans/{studentId:int}/{year:int}/{month:int}/Edit")]
public class StaffPlanEditController : Controller
{
    private readonly AppDbContext _db;

    public StaffPlanEditController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int studentId, int year, int month)
    {
        var target = await FindAsync(studentId, year, month);
        if (target == null) return NotFound();
        var (student, plan, unit) = target.Value;

        var data = await new PlanMonthLoader(_db).LoadAsync(student, unit, year, month, Today());
        var rules = data.Rules;
        var model = new StaffPlanEditViewModel
        {
            StudentId = student.Id,
            StudentName = student.User.FullName,
            StudentNo = student.User.LoginNo,
            Saved = TempData["Saved"] != null,
            ErrorMessage = TempData["Error"] as string,
            Calendar = new StudentPlanViewModel
            {
                Year = year, Month = month, MonthTitle = new DateOnly(year, month, 1).ToString("MMMM yyyy"),
                CanEdit = true, WorkHours = rules.ShiftHoursText, MinDays = rules.MinDaysPerWeek, MaxDays = rules.MaxDaysPerWeek,
                Days = data.Days, Status = plan.Status, StudentNote = plan.StudentNote
            }
        };
        return View(model);
    }

    // days: "yyyy-MM-dd" -> "Full" / "Morning" / "Afternoon" (yalnız yarından sonraki günler formda); reason: değişiklik nedeni
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(int studentId, int year, int month, Dictionary<string, string>? days, string? reason)
    {
        // Öğrencinin gönderimiyle aynı: birim satırı kilitlenir, kontenjan aynı anda iki kişiye verilmez
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var target = await FindAsync(studentId, year, month);
        if (target == null) return NotFound();
        var (student, plan, unit) = target.Value;
        await _db.Units.FromSqlInterpolated($"SELECT * FROM Units WITH (UPDLOCK) WHERE Id = {unit.Id}").ToListAsync();

        var today = Today();
        var data = await new PlanMonthLoader(_db).LoadAsync(student, unit, year, month, today);
        // Geçmiş ve bugünkü günler değişmez; haftalık sınırda komşu ayın günleri gibi sabit sayılır
        var fixedWeights = new Dictionary<DateOnly, decimal>(data.OtherMonthWeights);
        foreach (var day in plan.Days.Where(d => d.WorkDate <= today)) fixedWeights[day.WorkDate] = PlanRules.Weight(day.Shift);
        PlanRules.ApplyChoices(data.Days, days);
        // İzinli günler değiştirilemez (önce öğrenci izni geri almalı): takvimde seçim kutusu yok, plandaki hâliyle kalır
        var leaveDates = await LeaveData.Active(_db).Where(l => l.StudentId == studentId && l.Date.Year == year && l.Date.Month == month).Select(l => l.Date).ToListAsync();
        foreach (var day in data.Days.Where(d => d.Date > today && leaveDates.Contains(d.Date))) day.Shift = plan.Days.FirstOrDefault(p => p.WorkDate == day.Date)?.Shift;
        // Sigorta için ayda en az 1 gün (19 Kasım): geçmiş ve ileri günlerden izinli olmayan en az biri kalmalı
        var working = plan.Days.Count(d => d.WorkDate <= today && !leaveDates.Contains(d.WorkDate))
            + data.Days.Count(d => d.Date > today && d.Shift != null && !leaveDates.Contains(d.Date));

        string? error = null;
        if (string.IsNullOrWhiteSpace(reason)) error = "Değişiklik nedenini yazın.";
        else if (reason.Trim().Length > 500) error = "Neden en fazla 500 karakter olabilir.";
        var hasPastDays = plan.Days.Any(d => d.WorkDate <= today);
        error ??= PlanRules.Validate(data.Days, reason, fixedWeights, data.Rules, allowEmpty: hasPastDays);
        if (error == null && working == 0) error = "Ayda izinli olmayan en az 1 çalışma günü kalmalı (sigorta).";
        if (error == null)   // İŞKUR boyunca en fazla gün (140, Ayarlar'dan; 19 Kasım): bu planın geçmiş/bugünkü günleri olduğu gibi, ileri günleri formdaki hâliyle sayılır
        {
            var thisPlan = ProgramDayRules.Count(plan.Days.Where(d => d.WorkDate <= today), leaveDates, today)
                + data.Days.Where(d => d.Date > today && d.Shift != null && !leaveDates.Contains(d.Date)).Sum(d => PlanRules.Weight(d.Shift!.Value));
            error = ProgramDayRules.Check(await ProgramDays.CountAsync(_db, studentId, today, plan.Id), thisPlan, data.Rules.ProgramMaxDays);
        }
        var changes = error == null ? PlanWriter.UpdateFutureDays(_db, plan, data, today) : new List<string>();
        if (error == null && changes.Count == 0) error = "Planda değişiklik yapılmadı.";
        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToAction("Index", new { studentId, year, month });
        }

        Audit.Add(_db, CurrentUser.Id(User), "Plan değiştirildi",
            $"{TurkishText.Genitive(student.User.FullName)} {month:00}/{year} planı Fakülte Yönetimi tarafından değiştirildi ({string.Join(", ", changes)}): {reason!.Trim()}", student);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Saved"] = true;
        return RedirectToAction("Index", new { studentId, year, month });
    }

    // Düzenlenebilir plan: bekleyen ya da onaylı, ayın yarından sonraki günü var. Birim öğrencinin güncel birimi; yoksa
    // planın son gününün birimi (yeni gün bu birime yazılır, kontenjan bu birimden sayılır).
    private async Task<(Student Student, MonthlyPlan Plan, Unit Unit)?> FindAsync(int studentId, int year, int month)
    {
        var visible = await StudentScope.ForAsync(_db, User);
        var student = await visible.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == studentId);
        var plan = await _db.MonthlyPlans.Include(p => p.Days).ThenInclude(d => d.Unit).Include(p => p.Days).ThenInclude(d => d.Attendance)
            .FirstOrDefaultAsync(p => p.StudentId == studentId && p.Year == year && p.Month == month);
        if (student == null || plan == null || plan.Days.Count == 0) return null;
        if (plan.Status == ApprovalStatus.Rejected) return null;   // reddedilen planı öğrenci düzeltir
        if (new DateOnly(year, month, 1).AddMonths(1).AddDays(-1) <= Today()) return null;

        var unit = await CurrentUnit.ForStudentAsync(_db, studentId) ?? plan.Days.OrderBy(d => d.WorkDate).Last().Unit;
        return (student, plan, unit);
    }

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.Now);
}
