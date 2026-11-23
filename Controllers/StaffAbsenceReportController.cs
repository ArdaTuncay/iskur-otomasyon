using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Danışmanın devamsızlık bildirimi formu (/Staff/Students/{id}/AbsenceReport). Tasarımda yok (gereksinim §8).
// Yalnız öğrencinin güncel danışmanı bildirir; bildirim bölüm başkanına düşer (Bildirimler) ve ona e-posta gider.
[Authorize(Roles = "Advisor,DepartmentHead")]
[Route("Staff/Students/{id:int}/AbsenceReport")]
public class StaffAbsenceReportController : Controller
{
    private readonly AppDbContext _db;
    private readonly MailSender _mail;

    public StaffAbsenceReportController(AppDbContext db, IConfiguration config, IWebHostEnvironment env)
    {
        _db = db;
        _mail = new MailSender(config, env.ContentRootPath);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int id)
    {
        var student = await FindAdviseeAsync(id);
        if (student == null) return NotFound();
        return View(await FillAsync(new AbsenceReportFormViewModel(), student));
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(int id, AbsenceReportFormViewModel form)
    {
        var student = await FindAdviseeAsync(id);
        if (student == null) return NotFound();

        form.Error = AbsenceReportRules.ValidateNew(form.StartDate, form.EndDate, form.Description, DateOnly.FromDateTime(DateTime.Now));
        if (form.Error != null) return View(await FillAsync(form, student));

        var userId = CurrentUser.Id(User);
        var report = new AbsenceReport
        {
            StudentId = id, ReportedByUserId = userId, StartDate = form.StartDate!.Value, EndDate = form.EndDate!.Value,
            Description = form.Description!.Trim(), Status = ReportStatus.AtDepartmentHead
        };
        _db.AbsenceReports.Add(report);
        var advisor = await _db.Users.FirstAsync(u => u.Id == userId);
        Audit.Add(_db, userId, "Devamsızlık bildirimi", $"{TurkishText.Genitive(student.User.FullName)} devamsızlığı birim yetkilisine bildirildi", student);
        await _db.SaveChangesAsync();
        await new ReportMailer(_db, _mail).NewReportAsync(report, student, advisor.FullName);

        TempData["ReportSaved"] = "Bildirim birim yetkilisine gönderildi.";
        return RedirectToAction("Index", "StaffNotifications");
    }

    // Kapsamda ve kullanıcının güncel danışmanı olduğu öğrenci
    private async Task<Student?> FindAdviseeAsync(int id)
    {
        var visible = await StudentScope.ForAsync(_db, User);
        var student = await visible.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (student == null || !await TaskLoader.IsCurrentAdvisorAsync(_db, CurrentUser.Id(User), id)) return null;
        return student;
    }

    private async Task<AbsenceReportFormViewModel> FillAsync(AbsenceReportFormViewModel form, Student student)
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var standing = (await StudentStandings.LoadAsync(_db, new List<int> { student.Id }, rules))[student.Id];
        form.StudentId = student.Id;
        form.StudentName = student.User.FullName;
        form.Absences = $"{standing.Absences:0.#} / {standing.AbsenceLimit} gün";
        return form;
    }
}
