using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin Profil sayfası (/Student/Profile): kişisel ve çalışma bilgileri, bağlantılar, çıkış.
// Çıkış düğmesi AccountController.Logout'a gider (Views/Shared/_LogoutForm.cshtml).
// Bildirim anahtarları değişince tercih hemen kaydedilir (profile.js formu gönderir).
[Authorize(Roles = "Student")]
[Route("Student/Profile")]
public class StudentProfileController : Controller
{
    private readonly AppDbContext _db;

    public StudentProfileController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var userId = CurrentUser.Id(User);
        var student = await _db.Students
            .Include(s => s.User)
            .Include(s => s.Department)
            .Include(s => s.Unit)
            .FirstOrDefaultAsync(s => s.UserId == userId);
        if (student == null) return Forbid();

        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var term = await _db.Terms.FirstOrDefaultAsync(t => t.IsActive);

        // Bu haftanın onaylı günleri: "Salı · Perşembe"
        var monday = WorkDayRules.StartOfWeek(DateOnly.FromDateTime(DateTime.Now));
        var approvedDays = await _db.WorkDaySelections
            .Where(s => s.StudentId == student.Id && s.Status == ApprovalStatus.Approved)
            .Where(s => s.WorkDate >= monday && s.WorkDate <= monday.AddDays(6))
            .OrderBy(s => s.WorkDate)
            .ToListAsync();
        var dayNames = approvedDays.Select(s => s.WorkDate.ToString("dddd")).ToList();

        var model = new StudentProfileViewModel
        {
            Initials = student.User.Initials,
            FullName = student.User.FullName,
            StudentNo = student.User.LoginNo,
            Department = student.Department.Name,
            Unit = student.Unit?.Name ?? "Atanmadı",
            EducationType = student.EducationType == EducationType.First ? "1. Öğretim" : "2. Öğretim",
            TermName = term?.Name ?? "",
            WorkHours = $"{rules.WorkStart:HH:mm}–{rules.WorkEnd:HH:mm}",
            SelectedDays = dayNames.Count > 0 ? string.Join(" · ", dayNames) : "Henüz seçili gün yok",
            NotifyReminder = student.NotifyReminder,
            NotifyDecision = student.NotifyDecision,
            NationalId = student.NationalId ?? "—",
            Iban = RegistrationRules.FormatIban(student.Iban),
            Phone = RegistrationRules.FormatPhone(student.User.Phone),
            Email = student.User.Email ?? "—",
            EnrollmentYear = student.EnrollmentYear?.ToString() ?? "—"
        };
        return View(model);
    }

    // Bildirimler kartı. İşaretsiz anahtar forma gönderilmez, o zaman false gelir.
    [HttpPost("Notifications")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Notifications(bool notifyReminder, bool notifyDecision)
    {
        var userId = CurrentUser.Id(User);
        var student = await _db.Students.FirstOrDefaultAsync(s => s.UserId == userId);
        if (student == null) return Forbid();

        student.NotifyReminder = notifyReminder;
        student.NotifyDecision = notifyDecision;
        await _db.SaveChangesAsync();
        return RedirectToAction("Index");
    }
}
