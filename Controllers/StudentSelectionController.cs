using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin aylık çalışma planı (Günlerim, /Student/Selection). Takvimde ayın iş günleri renkli görünür; öğrenci her gün
// için tam gün ya da yarım gün seçer ve planı onaya gönderir. Kurallar sunucuda yeniden kontrol edilir (PlanRules).
// Düzenleme: sonraki ayın planı plan girme döneminde (Ayarlar, varsayılan her ayın 15–25'i); bu ayın planı yalnız hiç planı
// olmayan öğrenci için (ay ortasında katılan), kalan günlere. Reddedilen plan her zaman düzeltilip yeniden gönderilir.
[Authorize(Roles = "Student")]
[Route("Student/Selection")]
public class StudentSelectionController : Controller
{
    private readonly AppDbContext _db;

    public StudentSelectionController(AppDbContext db)
    {
        _db = db;
    }

    // month: "current" (bu ay) ya da "next" (gelecek ay); boşsa plan girme dönemindeyse gelecek ay, değilse bu ay.
    // day: onaylı planda dokunulan gün (19 Kasım): takvimin altında "İzin al" / "İzni geri al" kartı açılır.
    [HttpGet("")]
    public async Task<IActionResult> Index(string? month, DateOnly? day)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();
        var unit = await CurrentUnit.ForStudentAsync(_db, student.Id);
        var closedMessage = await ClosedMessageAsync(student, unit);
        if (closedMessage != null)
        {
            ViewData["Message"] = closedMessage;
            return View("Closed");
        }

        var today = DateOnly.FromDateTime(DateTime.Now);
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var isNext = month == "next" || (month == null && PlanRules.IsWindowOpen(today, rules));
        var target = isNext ? new DateOnly(today.Year, today.Month, 1).AddMonths(1) : new DateOnly(today.Year, today.Month, 1);

        var data = await new PlanMonthLoader(_db).LoadAsync(student, unit!, target.Year, target.Month, today);
        var model = new StudentPlanViewModel
        {
            Year = target.Year,
            Month = target.Month,
            MonthTitle = target.ToString("MMMM yyyy"),
            IsNextMonth = isNext,
            CanEdit = PlanRules.CanEdit(data.Plan?.Status, isNext, today, rules),
            WindowText = $"Gelecek ayın planı her ayın {rules.PlanOpenDay}. ile {rules.PlanCloseDay}. günleri arasında girilir ve düzeltilir. Reddedilen plan her zaman düzeltilip yeniden gönderilebilir.",
            WorkHours = rules.ShiftHoursText,
            MinDays = rules.MinDaysPerWeek,
            MaxDays = rules.MaxDaysPerWeek,
            Days = data.Days,
            Status = data.Plan?.Status,
            RejectReason = data.Plan?.RejectReason,
            StudentNote = data.Plan?.StudentNote,
            Saved = TempData["Saved"] != null,
            ErrorMessage = TempData["Error"] as string,
            ProgramDaysLeft = await ProgramDays.RemainingTextAsync(_db, student.Id, today, rules),
            CanPickLeaveDay = data.Plan?.Status == ApprovalStatus.Approved,
            Today = today,
            LeaveMessage = TempData["LeaveMessage"] as string,
            LeaveError = TempData["LeaveError"] as string
        };
        if (model.CanPickLeaveDay && day != null && day.Value.Year == target.Year && day.Value.Month == target.Month)
        {
            model.DayCard = await LeaveData.DayCardAsync(_db, student.Id, day.Value, rules, today);
        }
        return View(model);
    }

    // Planı Onaya Gönder. days: "yyyy-MM-dd" -> "Full" / "Morning" / "Afternoon" (boşsa o gün plana girmez)
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(int year, int month, Dictionary<string, string>? days, string? note)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();
        var unit = await CurrentUnit.ForStudentAsync(_db, student.Id);
        if (await ClosedMessageAsync(student, unit) != null) return RedirectToAction("Index");   // sunucu da reddeder

        var today = DateOnly.FromDateTime(DateTime.Now);
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var isNext = year == thisMonth.AddMonths(1).Year && month == thisMonth.AddMonths(1).Month;
        if (!isNext && (year != thisMonth.Year || month != thisMonth.Month)) return RedirectToAction("Index");
        var monthKey = isNext ? "next" : "current";

        // Transaction + birim satırı kilidi: aynı birimden iki öğrenci aynı anda gönderirse ikincisi birincisini bekler ve
        // güncel kontenjanı görür; son yer iki kişiye birden verilmez
        await using var transaction = await _db.Database.BeginTransactionAsync();
        await _db.Units.FromSqlInterpolated($"SELECT * FROM Units WITH (UPDLOCK) WHERE Id = {unit!.Id}").ToListAsync();

        var data = await new PlanMonthLoader(_db).LoadAsync(student, unit, year, month, today);
        var error = PlanRules.CanEdit(data.Plan?.Status, isNext, today, data.Rules) ? null : "Bu ayın planı şu an değiştirilemez.";
        PlanRules.ApplyChoices(data.Days, days);
        error ??= PlanRules.Validate(data.Days, note, data.OtherMonthWeights, data.Rules);
        if (error == null)   // İŞKUR boyunca en fazla gün (140, Ayarlar'dan; 19 Kasım): bu ayın eski planı yerine formdaki günler sayılır
        {
            var chosen = data.Days.Where(d => d.Shift != null).Sum(d => PlanRules.Weight(d.Shift!.Value));
            error = ProgramDayRules.Check(await ProgramDays.CountAsync(_db, student.Id, today, data.Plan?.Id), chosen, data.Rules.ProgramMaxDays);
        }
        if (error == null && data.Plan != null && await _db.Attendances.AnyAsync(a => a.PlanDay.MonthlyPlanId == data.Plan.Id))
        {
            error = "Giriş yapılmış günü olan plan değiştirilemez.";
        }
        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToAction("Index", new { month = monthKey });
        }

        var plan = PlanWriter.Save(_db, student, data, year, month, note);
        var weight = data.Days.Where(d => d.Shift != null).Sum(d => PlanRules.Weight(d.Shift!.Value));
        Audit.Add(_db, student.UserId, "Plan gönderildi", $"{student.User.FullName} {plan.Month:00}/{plan.Year} planını onaya gönderdi ({weight:0.#} gün)", student);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Saved"] = true;
        return RedirectToAction("Index", new { month = monthKey });
    }

    // Plan sayfası kapalıysa nedeni: programa katılım sona ermiş (pasif) ya da birim atanmamış (kontenjan birime göre)
    private async Task<string?> ClosedMessageAsync(Student student, Unit? unit)
    {
        if (!await ProgramStatus.IsActiveAsync(_db, student.Id)) return "Programa katılımınız sona erdi; çalışma planı giremezsiniz.";
        if (unit == null) return "Biriminiz henüz atanmadı. Fakülte Yönetimi biriminizi atadığında çalışma planınızı girebilirsiniz.";
        return null;
    }

    private Task<Student?> GetStudentAsync()
    {
        var userId = CurrentUser.Id(User);
        return _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.UserId == userId);
    }
}
