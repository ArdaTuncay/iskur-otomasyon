using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Fakülte Yönetimi'nin devam kaydı düzeltme sayfası (/Staff/Students/{id}/Attendance). Tasarımda yok (gereksinim §6):
// onaylı plan günleri listelenir, bir gün seçilip giriş/çıkış saati nedeniyle düzeltilir. Öğrenci geldiği hâlde okutamadıysa
// yeni devam kaydı açılır. Eski ve yeni değerler, neden ve düzelten kullanıcı AttendanceCorrections'ta saklanır, silinmez.
// Bölüm başkanı ve danışman kendi kapsamlarındaki öğrencinin kayıtlarını salt okur (gereksinim §2.2, §2.3).
[Authorize(Roles = "Staff,DepartmentHead,Advisor")]
[Route("Staff/Students/{id:int}/Attendance")]
public class StaffAttendanceController : Controller
{
    private readonly AppDbContext _db;

    public StaffAttendanceController(AppDbContext db)
    {
        _db = db;
    }

    // month: ay seçici ("yyyy-MM"); boşsa katılım dönemindeki son günler
    [HttpGet("")]
    public async Task<IActionResult> Index(int id, int? day, string? month)
    {
        var visible = await StudentScope.ForAsync(_db, User);
        var student = await visible.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();
        if (!User.IsInRole("Staff")) day = null;   // düzeltme formu yalnız Fakülte Yönetimi'ne

        var form = new AttendanceFormViewModel { PlanDayId = day, CanCorrect = User.IsInRole("Staff"), Saved = TempData["AttendanceSaved"] != null };
        var planDay = day == null ? null : await FindPlanDayAsync(id, day.Value);
        if (planDay?.Attendance != null)
        {
            form.CheckIn = TimeOnly.FromDateTime(planDay.Attendance.CheckInAt.ToLocalTime());
            form.CheckOut = planDay.Attendance.CheckOutAt == null ? null : TimeOnly.FromDateTime(planDay.Attendance.CheckOutAt.Value.ToLocalTime());
        }
        return View(await FillAsync(form, student, planDay, month));
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Staff")]
    public async Task<IActionResult> Index(int id, AttendanceFormViewModel form)
    {
        var student = await _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();

        // Plan günü bu öğrencinin onaylı planından olmalı (adresteki/formdaki kimliğe güvenilmez)
        var planDay = form.PlanDayId == null ? null : await FindPlanDayAsync(id, form.PlanDayId.Value);
        var today = DateOnly.FromDateTime(DateTime.Now);
        form.Error = planDay == null ? "Listeden bir gün seçin."
            : CorrectionRules.Validate(planDay.WorkDate, form.CheckIn, form.CheckOut, form.Reason, today);
        if (form.Error != null) return View(await FillAsync(form, student, planDay));

        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var attendance = planDay!.Attendance;
        var correction = new AttendanceCorrection
        {
            OldCheckInAt = attendance?.CheckInAt,
            OldCheckOutAt = attendance?.CheckOutAt,
            Reason = form.Reason!.Trim(),
            CorrectedByUserId = CurrentUser.Id(User)
        };
        if (attendance == null)
        {
            attendance = new Attendance { PlanDayId = planDay.Id };
            _db.Attendances.Add(attendance);
        }

        // Saatler yerel girilir, UTC saklanır (QR kayıtları gibi). Saat ve geç giriş QR'daki kuralla yeniden hesaplanır.
        attendance.CheckInAt = ToUtc(planDay.WorkDate, form.CheckIn!.Value);
        attendance.CheckOutAt = form.CheckOut == null ? null : ToUtc(planDay.WorkDate, form.CheckOut.Value);
        attendance.Hours = form.CheckOut == null ? null : PlanRules.Hours(planDay.Shift, rules);
        attendance.IsLate = PlanRules.IsLate(planDay.Shift, form.CheckIn.Value, rules);
        correction.Attendance = attendance;
        correction.NewCheckInAt = attendance.CheckInAt;
        correction.NewCheckOutAt = attendance.CheckOutAt;
        _db.AttendanceCorrections.Add(correction);

        var checkOutText = form.CheckOut?.ToString("HH:mm") ?? "yok";
        Audit.Add(_db, CurrentUser.Id(User), "Devam kaydı düzeltildi",
            $"{TurkishText.Genitive(student.User.FullName)} {planDay.WorkDate:d MMMM} kaydı düzeltildi (giriş {form.CheckIn:HH:mm}, çıkış {checkOutText}): {correction.Reason}", student);
        await _db.SaveChangesAsync();

        TempData["AttendanceSaved"] = true;
        return RedirectToAction("Index", new { id });
    }

    private Task<PlanDay?> FindPlanDayAsync(int studentId, int planDayId)
    {
        return PlanDayQueries.Approved(_db).Include(d => d.Attendance)
            .FirstOrDefaultAsync(d => d.Id == planDayId && d.MonthlyPlan.StudentId == studentId);
    }

    private static DateTime ToUtc(DateOnly date, TimeOnly time)
    {
        return date.ToDateTime(time, DateTimeKind.Local).ToUniversalTime();
    }

    // Gün listesi (seçilen ay ya da katılım dönemi) ve düzeltme geçmişi (en yeni önce)
    private async Task<AttendanceFormViewModel> FillAsync(AttendanceFormViewModel form, Student student, PlanDay? selected, string? month = null)
    {
        form.StudentId = student.Id;
        form.StudentName = student.User.FullName;
        form.CanCorrect = User.IsInRole("Staff");
        form.Months = await AttendanceDays.MonthsAsync(_db, student.Id);
        form.Month = AttendanceDays.ParseMonth(month, form.Months);
        form.Days = await AttendanceDays.LoadAsync(_db, student.Id, form.Month);
        if (selected != null) form.SelectedDay = $"{selected.WorkDate:d MMMM dddd} · {PlanRules.ShiftName(selected.Shift)}";

        var corrections = await _db.AttendanceCorrections.Include(c => c.CorrectedByUser).Include(c => c.Attendance.PlanDay)
            .Where(c => c.Attendance.PlanDay.MonthlyPlan.StudentId == student.Id)
            .OrderByDescending(c => c.CreatedAt).ToListAsync();
        foreach (var c in corrections)
        {
            form.Corrections.Add(new CorrectionRow
            {
                Title = $"{c.Attendance.PlanDay.WorkDate:d MMMM}: giriş {Time(c.OldCheckInAt)} → {Time(c.NewCheckInAt)}, çıkış {Time(c.OldCheckOutAt)} → {Time(c.NewCheckOutAt)}",
                Meta = $"{c.Reason} · {c.CorrectedByUser.FullName} · {c.CreatedAt.ToLocalTime():d MMMM HH:mm}"
            });
        }
        return form;
    }

    private static string Time(DateTime? utc) => utc == null ? "—" : utc.Value.ToLocalTime().ToString("HH:mm");
}
