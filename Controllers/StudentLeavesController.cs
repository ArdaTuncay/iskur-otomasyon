using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin izinleri (/Student/Leaves; 19 Kasım toplantısı). İzin, Çalışma Planı'nda onaylı bir güne dokunup "İzin al"
// ile alınır (Take); onay beklemez, hemen haktan düşer. Gün gelmeden "İzni geri al" (Cancel) yapılabilir. Bu sayfa izin
// hakkını ve bütün izinleri gösterir. Kurallar LeaveRules'ta; öğrenci formdan değil giriş yapan kullanıcıdan bulunur.
[Authorize(Roles = "Student")]
[Route("Student/Leaves")]
public class StudentLeavesController : Controller
{
    private readonly AppDbContext _db;

    public StudentLeavesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var model = new StudentLeavesViewModel
        {
            Leave = await LeaveData.SummaryAsync(_db, student.Id, rules),
            Rows = await LeaveData.RowsAsync(_db, student.Id)
        };
        return View(model);
    }

    // "İzin al": date, onaylı plandaki gün
    [HttpPost("Take")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Take(DateOnly date)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var planDay = await PlanDayQueries.Approved(_db).Include(d => d.Attendance)
            .FirstOrDefaultAsync(d => d.MonthlyPlan.StudentId == student.Id && d.WorkDate == date);
        var monthDays = await PlanDayQueries.Approved(_db).Include(d => d.Attendance)
            .Where(d => d.MonthlyPlan.StudentId == student.Id && d.WorkDate.Year == date.Year && d.WorkDate.Month == date.Month).ToListAsync();
        var holidays = await _db.Holidays.ToListAsync();
        var activeLeaves = await LeaveData.Active(_db).Where(l => l.StudentId == student.Id).ToListAsync();
        var summary = await LeaveData.SummaryAsync(_db, student.Id, rules);
        var error = await ProgramStatus.IsActiveAsync(_db, student.Id) ? null : "Programa katılımınız sona erdi; izin alamazsınız.";
        error ??= LeaveRules.CanTake(planDay, monthDays, holidays, activeLeaves, summary, today);
        if (error != null) return Back(date, today, error, null);

        var days = PlanRules.Weight(planDay!.Shift);
        _db.Leaves.Add(new Leave { StudentId = student.Id, Date = date, Days = days });
        Audit.Add(_db, student.UserId, "İzin alındı", $"{student.User.FullName} {date:d MMMM yyyy} için izin aldı ({days:0.#} gün)", student);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)   // aynı gün için iki kez basıldıysa benzersiz indeks ikinciyi reddeder
        {
            return Back(date, today, "Bu gün için zaten izin aldınız.", null);
        }
        return Back(date, today, null, $"{date:d MMMM} için izniniz kaydedildi; izin hakkınızdan {days:0.#} gün düştü.");
    }

    // "İzni geri al": yalnız gün gelmeden. İzin silinmez, geri alındı olarak işaretlenir.
    [HttpPost("Cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(DateOnly date)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var leave = await LeaveData.Active(_db).FirstOrDefaultAsync(l => l.StudentId == student.Id && l.Date == date);
        var error = LeaveRules.CanCancel(leave, today);
        if (error != null) return Back(date, today, error, null);

        leave!.CancelledAt = DateTime.UtcNow;
        Audit.Add(_db, student.UserId, "İzin geri alındı", $"{student.User.FullName} {date:d MMMM yyyy} iznini geri aldı", student);
        await _db.SaveChangesAsync();
        return Back(date, today, null, $"{date:d MMMM} izniniz geri alındı; gün yeniden çalışma günü.");
    }

    // Çalışma Planı'nda aynı güne döner; mesaj gün kartında bir kez gösterilir
    private IActionResult Back(DateOnly date, DateOnly today, string? error, string? message)
    {
        TempData["LeaveError"] = error;
        TempData["LeaveMessage"] = message;
        var month = date.Year == today.Year && date.Month == today.Month ? "current" : "next";
        return RedirectToAction("Index", "StudentSelection", new { month, day = date.ToString("yyyy-MM-dd") });
    }

    private Task<Student?> GetStudentAsync()
    {
        var userId = CurrentUser.Id(User);
        return _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.UserId == userId);
    }
}
