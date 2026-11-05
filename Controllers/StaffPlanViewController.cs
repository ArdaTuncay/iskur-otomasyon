using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Çalışma tablosu (/Staff/Plans/{öğrenci}/{yıl}/{ay}): Aylık planlar'daki ve Onaylar'daki "Çalışma tablosunu göster" ile
// açılır (31 Ekim ve 4 Kasım, kullanıcı isteği; Onaylar'dan gelince ?from=approvals). 5 Kasım: Öğrenciler'den de açılır (?back=). Öğrencinin o ayki planı öğrenci takvimiyle aynı görünümde, salt okunur; üstte gün ve saat, haftalık düzen,
// gönderim ve son değişiklik tarihi, karar (gereksinim §4: planın onaylanıp onaylanmadığı ve hangi tarihte değiştirildiği).
// Üç personel rolü kendi kapsamıyla açar (StudentScope); Fakülte Yönetimi buradan düzenleme sayfasına geçer.
[Authorize(Roles = "Staff,DepartmentHead,Advisor")]
[Route("Staff/Plans/{studentId:int}/{year:int}/{month:int}")]
public class StaffPlanViewController : Controller
{
    private readonly AppDbContext _db;

    public StaffPlanViewController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int studentId, int year, int month, string? from, string? back)
    {
        var visible = await StudentScope.ForAsync(_db, User);
        var student = await visible.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == studentId);
        var plan = await _db.MonthlyPlans.Include(p => p.Days).ThenInclude(d => d.Unit).Include(p => p.DecidedByUser)
            .FirstOrDefaultAsync(p => p.StudentId == studentId && p.Year == year && p.Month == month);
        if (student == null || plan == null || plan.Days.Count == 0) return NotFound();

        // Takvim planın biriminden hazırlanır (öğrencinin birimi sonradan değişmiş olabilir)
        var unit = plan.Days.OrderBy(d => d.WorkDate).Last().Unit;
        var data = await new PlanMonthLoader(_db).LoadAsync(student, unit, year, month, DateOnly.FromDateTime(DateTime.Now));
        var rules = data.Rules;
        var status = LeaveRules.StatusChip(plan.Status);   // Bekliyor / Onaylandı / Reddedildi (talep çipleriyle aynı)
        var days = plan.Days.Sum(d => PlanRules.Weight(d.Shift));
        var hours = plan.Days.Sum(d => PlanRules.Hours(d.Shift, rules));
        var model = new StaffPlanDetailViewModel
        {
            StudentId = student.Id,
            StudentName = student.User.FullName,
            StudentNo = student.User.LoginNo,
            StatusText = status.Label,
            ChipClass = status.ChipClass,
            Totals = $"{days:0.#} gün · {hours:0.#} saat",
            Pattern = PlanPattern.Text(plan.Days.ToList()),
            Sent = plan.CreatedAt.ToLocalTime().ToString("d MMMM yyyy HH:mm"),
            Updated = plan.UpdatedAt.ToLocalTime().ToString("d MMMM yyyy HH:mm"),
            Decision = plan.DecidedAt == null ? null : $"{plan.DecidedByUser?.FullName ?? "Sistem"} · {plan.DecidedAt.Value.ToLocalTime():d MMMM yyyy HH:mm}",
            RejectReason = plan.RejectReason,
            CanEdit = User.IsInRole("Staff") && StaffPlansViewModel.PlanEditable(plan.Status, year, month),
            FromApprovals = from == "approvals",
            StudentsUrl = Url.IsLocalUrl(back) ? back : null,   // yalnız site içi adres (başka siteye yönlendirme olmasın)
            Calendar = new StudentPlanViewModel
            {
                Year = year, Month = month, MonthTitle = new DateOnly(year, month, 1).ToString("MMMM yyyy"), CanEdit = false,
                WorkHours = rules.ShiftHoursText, MinDays = rules.MinDaysPerWeek, MaxDays = rules.MaxDaysPerWeek,
                Days = data.Days, Status = plan.Status, StudentNote = plan.StudentNote
            }
        };
        return View(model);
    }
}
