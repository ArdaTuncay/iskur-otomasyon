using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Ayarlar sayfasındaki "Tatil ve muafiyet günleri" kartının ekle / sil işlemleri (/Staff/Settings/Holidays).
// Ayarlar controller'ı 150 satırı geçmesin diye ayrıldı; sayfa yine Ayarlar'ın görünümüdür.
[Authorize(Roles = "Staff")]
[Route("Staff/Settings/Holidays")]
public class StaffHolidaysController : Controller
{
    private const string SettingsView = "~/Views/StaffSettings/Index.cshtml";
    private readonly AppDbContext _db;

    public StaffHolidaysController(AppDbContext db)
    {
        _db = db;
    }

    // "Tatil / muafiyet günü ekle" (satır içi form). Hata varsa Ayarlar sayfası form açık olarak yeniden gösterilir.
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(HolidayForm newHoliday)
    {
        var term = await _db.Terms.FirstAsync(t => t.IsActive);
        var error = SettingsRules.ValidateHoliday(newHoliday, term);
        if (error != null)
        {
            var model = await new SettingsPageLoader(_db).LoadAsync();
            model.NewHoliday = newHoliday;
            model.HolidayFormOpen = true;
            model.HolidayError = error;
            return View(SettingsView, model);
        }

        var name = newHoliday.Name!.Trim();
        var dates = DateText.Range(newHoliday.StartDate!.Value, newHoliday.EndDate!.Value);
        _db.Holidays.Add(new Holiday
        {
            TermId = term.Id,
            Name = name,
            StartDate = newHoliday.StartDate.Value,
            EndDate = newHoliday.EndDate.Value,
            Kind = newHoliday.Kind
        });
        var kind = newHoliday.Kind == HolidayKind.Exemption ? "muafiyet" : "tatil";
        Log("Tatil eklendi", $"{dates} {kind} günü olarak eklendi ({name})");
        await _db.SaveChangesAsync();
        return RedirectToAction("Index", "StaffSettings");
    }

    // Yanlış girilen tatili geri almak için "Sil" (tasarımda yok, istek üzerine eklendi)
    [HttpPost("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var holiday = await _db.Holidays.FirstOrDefaultAsync(h => h.Id == id);
        if (holiday != null)
        {
            _db.Holidays.Remove(holiday);
            Log("Tatil silindi", $"{DateText.Range(holiday.StartDate, holiday.EndDate)} {holiday.Name} silindi");
            await _db.SaveChangesAsync();
        }
        return RedirectToAction("Index", "StaffSettings");
    }

    private void Log(string action, string detail)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        _db.AuditLogs.Add(new AuditLog { UserId = userId, Action = action, Detail = detail });
    }
}
