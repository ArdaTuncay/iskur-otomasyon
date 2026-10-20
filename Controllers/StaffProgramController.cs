using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Fakülte Yönetimi'nin öğrencinin programa katılımını bitirdiği ya da yeniden başlattığı form (/Staff/Students/{id}/Program).
// Tasarımda yok, öğrenci formunun düzeniyle yapıldı (kullanıcı onayıyla). Kayıtlar silinmez: bitişte açık dönem kapanır,
// yeniden katılımda yeni dönem açılır. Pasif öğrenci giriş yapabilir ama plan giremez, QR okutamaz, talep gönderemez.
[Authorize(Roles = "Staff")]
[Route("Staff/Students/{id:int}/Program")]
public class StaffProgramController : Controller
{
    private readonly AppDbContext _db;

    public StaffProgramController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int id)
    {
        var student = await _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();

        var today = DateOnly.FromDateTime(DateTime.Now);
        return View("Form", await FillAsync(new ProgramFormViewModel { EndDate = today, StartDate = today }, student));
    }

    [HttpPost("End")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> End(int id, ProgramFormViewModel form)
    {
        var student = await _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        var open = await _db.ProgramPeriods.FirstOrDefaultAsync(p => p.StudentId == id && p.EndDate == null);
        if (student == null || open == null) return NotFound();

        form.Error = ProgramPeriodRules.ValidateEnd(open.StartDate, form.EndDate, form.EndKind, form.EndReason, DateOnly.FromDateTime(DateTime.Now));
        if (form.Error != null) return View("Form", await FillAsync(form, student));

        open.EndDate = form.EndDate;
        open.EndKind = form.EndKind;
        open.EndReason = string.IsNullOrWhiteSpace(form.EndReason) ? null : form.EndReason.Trim();
        open.EndedByUserId = CurrentUser.Id(User);
        open.EndedAt = DateTime.UtcNow;
        var kind = ProgramPeriodRules.EndKindName(form.EndKind);
        Audit.Add(_db, CurrentUser.Id(User), "Programdan çıkış", $"{TurkishText.Genitive(student.User.FullName)} programa katılımı bitti: {kind} ({form.EndDate:d MMMM yyyy}){ReasonText(open.EndReason)}", student);
        await _db.SaveChangesAsync();

        TempData["StudentSaved"] = $"Öğrencinin programa katılımı bitirildi ({kind}).";
        return RedirectToAction("Index", "StaffStudents", new { id });
    }

    [HttpPost("Restart")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restart(int id, ProgramFormViewModel form)
    {
        var student = await _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();
        if (await ProgramStatus.IsActiveAsync(_db, id)) return RedirectToAction("Index", new { id });   // zaten aktif

        var last = await _db.ProgramPeriods.Where(p => p.StudentId == id).OrderByDescending(p => p.StartDate).FirstOrDefaultAsync();
        var lastEnd = last?.EndDate ?? DateOnly.MinValue;
        form.Error = ProgramPeriodRules.ValidateRestart(lastEnd, form.StartDate, DateOnly.FromDateTime(DateTime.Now));
        if (form.Error != null) return View("Form", await FillAsync(form, student));

        _db.ProgramPeriods.Add(new ProgramPeriod { StudentId = id, StartDate = form.StartDate!.Value });
        Audit.Add(_db, CurrentUser.Id(User), "Programa yeniden katılım", $"{student.User.FullName} programa yeniden başladı ({form.StartDate:d MMMM yyyy})", student);
        await _db.SaveChangesAsync();

        TempData["StudentSaved"] = "Öğrenci programa yeniden başladı.";
        return RedirectToAction("Index", "StaffStudents", new { id });
    }

    // Dönemler en yeni önce: "21 Eyl 2026 – devam ediyor" ya da "1 Eyl 2025 – 30 Haz 2026 · Tamamladı"
    private async Task<ProgramFormViewModel> FillAsync(ProgramFormViewModel form, Student student)
    {
        var periods = await _db.ProgramPeriods.Where(p => p.StudentId == student.Id).OrderByDescending(p => p.StartDate).ToListAsync();
        form.Periods = new List<HistoryRow>();
        foreach (var period in periods)
        {
            var end = period.EndDate == null ? "devam ediyor" : period.EndDate.Value.ToString("d MMM yyyy");
            var kind = period.EndDate == null ? "Aktif" : ProgramPeriodRules.EndKindName(period.EndKind);
            form.Periods.Add(new HistoryRow { Period = $"{period.StartDate:d MMM yyyy} – {end}", Name = kind, IsCurrent = period.EndDate == null });
        }
        form.StudentId = student.Id;
        form.StudentName = student.User.FullName;
        form.IsActive = periods.Any(p => p.EndDate == null);
        return form;
    }

    private static string ReasonText(string? reason) => reason == null ? "" : $", gerekçe: {reason}";
}
