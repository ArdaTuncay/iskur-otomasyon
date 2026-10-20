using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Bildirimler (/Staff/Notifications): devamsızlık bildirimlerinin sistem içi listesi. Tasarımda yok (gereksinim §8).
// Bölüm başkanı bildirimi dekanlığa iletir (Fakülte Yönetimi'ne e-posta gider) ya da kapatır; Fakülte Yönetimi kapatır.
// Kayıt silinmez; kim ne zaman ilettiği/kapattığı ve notu saklanır. Liste ve yetki kuralları AbsenceReportRules'ta.
[Authorize(Roles = "Staff,DepartmentHead,Advisor")]
[Route("Staff/Notifications")]
public class StaffNotificationsController : Controller
{
    private readonly AppDbContext _db;
    private readonly MailSender _mail;

    public StaffNotificationsController(AppDbContext db, IConfiguration config, IWebHostEnvironment env)
    {
        _db = db;
        _mail = new MailSender(config, env.ContentRootPath);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var model = await AbsenceReportLoader.LoadAsync(_db, await CurrentUserAsync());
        model.Saved = TempData["ReportSaved"] as string;
        model.Error = TempData["ReportError"] as string;
        return View(model);
    }

    [HttpPost("{reportId:int}/Forward")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Forward(int reportId, string? note)
    {
        var user = await CurrentUserAsync();
        var report = await FindVisibleAsync(user, reportId);
        var error = report == null || !AbsenceReportRules.CanForward(user.Role, report.Status)
            ? "Bu bildirim iletilemez; liste yenilendi." : AbsenceReportRules.ValidateNote(note, required: false);
        if (error != null) return Back(error);

        report!.Status = ReportStatus.AtDean;
        report.ForwardedByUserId = user.Id;
        report.ForwardedAt = DateTime.UtcNow;
        report.ForwardNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        Audit.Add(_db, user.Id, "Devamsızlık bildirimi", $"{TurkishText.Genitive(report.Student.User.FullName)} devamsızlık bildirimi dekanlığa iletildi", report.Student);
        await _db.SaveChangesAsync();
        await new ReportMailer(_db, _mail).ForwardedAsync(report, user.FullName);
        return Back(null, "Bildirim dekanlığa iletildi.");
    }

    [HttpPost("{reportId:int}/Close")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int reportId, string? note)
    {
        var user = await CurrentUserAsync();
        var report = await FindVisibleAsync(user, reportId);
        var error = report == null || !AbsenceReportRules.CanClose(user.Role, report.Status)
            ? "Bu bildirim kapatılamaz; liste yenilendi." : AbsenceReportRules.ValidateNote(note, required: true);
        if (error != null) return Back(error);

        report!.Status = ReportStatus.Closed;
        report.ClosedByUserId = user.Id;
        report.ClosedAt = DateTime.UtcNow;
        report.CloseNote = note!.Trim();
        Audit.Add(_db, user.Id, "Devamsızlık bildirimi", $"{TurkishText.Genitive(report.Student.User.FullName)} devamsızlık bildirimi kapatıldı: {report.CloseNote}", report.Student);
        await _db.SaveChangesAsync();
        return Back(null, "Bildirim kapatıldı.");
    }

    private IActionResult Back(string? error, string? saved = null)
    {
        TempData["ReportError"] = error;
        TempData["ReportSaved"] = saved;
        return RedirectToAction("Index");
    }

    // Rol ve bölüm cookie'den değil veritabanından (StudentScope gibi)
    private async Task<User> CurrentUserAsync()
    {
        var userId = CurrentUser.Id(User);
        return await _db.Users.FirstAsync(u => u.Id == userId);
    }

    private async Task<AbsenceReport?> FindVisibleAsync(User user, int reportId)
    {
        var visibleIds = StudentScope.Visible(_db, user).Select(s => s.Id);
        return await _db.AbsenceReports.Include(r => r.Student.User)
            .FirstOrDefaultAsync(r => r.Id == reportId && visibleIds.Contains(r.StudentId));
    }
}
