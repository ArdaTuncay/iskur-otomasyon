using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Personel Ayarlar sayfası (/Staff/Settings): aktif dönem ve tarihleri, çalışma kuralları, tatil/muafiyet günleri.
// Her değişiklik AuditLogs'a, değişiklikle aynı SaveChanges içinde bir satır olarak yazılır.
[Authorize(Roles = "Staff")]
[Route("Staff/Settings")]
public class StaffSettingsController : Controller
{
    private readonly AppDbContext _db;

    public StaffSettingsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var model = await new SettingsPageLoader(_db).LoadAsync();
        model.Saved = TempData["SettingsSaved"] != null;   // TempData: yönlendirmeden sonra bir kez okunan mesaj
        return View(model);
    }

    // "Ayarları kaydet": önce hepsi doğrulanır; biri bile geçersizse hiçbir şey kaydedilmez
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(SettingsForm form)
    {
        var selected = await _db.Terms.FirstOrDefaultAsync(t => t.Id == form.TermId);
        var error = SettingsRules.Validate(form, selected, DateOnly.FromDateTime(DateTime.Now));
        if (error != null)
        {
            var model = await new SettingsPageLoader(_db).LoadAsync(form);   // yazılan değerler kaybolmasın
            model.Error = error;
            return View("Index", model);
        }

        var settings = await _db.Settings.ToListAsync();
        var current = new WorkDayRules(settings);   // mevcut değerler (metinden sayıya/saate çevrilmiş)
        var term = await _db.Terms.FirstAsync(t => t.IsActive);
        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Aktif dönem değişti: önce eskisi pasif yapılıp kaydedilir, sonra yenisi aktif olur
        // (veritabanındaki unique index aynı anda iki aktif dönemi engeller)
        if (selected!.Id != term.Id)
        {
            term.IsActive = false;
            await _db.SaveChangesAsync();
            selected.IsActive = true;
            Log("Dönem değişikliği", $"Aktif dönem {term.Name} yerine {selected.Name} yapıldı");
            term = selected;
        }

        Change(settings, SettingKeys.MinDaysPerWeek, form.MinDays.ToString(),
            $"Haftalık en az gün {TurkishText.FromTo(current.MinDaysPerWeek, form.MinDays)} değiştirildi");
        Change(settings, SettingKeys.MaxDaysPerWeek, form.MaxDays.ToString(),
            $"Haftalık en fazla gün {TurkishText.FromTo(current.MaxDaysPerWeek, form.MaxDays)} değiştirildi");
        Change(settings, SettingKeys.WorkStart, form.WorkStart!.Value.ToString("HH:mm"),
            $"Çalışma başlangıç saati {form.WorkStart:HH:mm} olarak değiştirildi");
        Change(settings, SettingKeys.WorkEnd, form.WorkEnd!.Value.ToString("HH:mm"),
            $"Çalışma bitiş saati {form.WorkEnd:HH:mm} olarak değiştirildi");
        Change(settings, SettingKeys.QrRefreshSeconds, form.QrSeconds.ToString(),
            $"QR yenileme süresi {form.QrSeconds} saniye olarak değiştirildi");
        Change(settings, SettingKeys.LateToleranceMinutes, form.LateTolerance.ToString(),
            $"Geç giriş toleransı {form.LateTolerance} dakika olarak değiştirildi");

        if (term.StartDate != form.TermStart || term.EndDate != form.TermEnd)
        {
            term.StartDate = form.TermStart!.Value;
            term.EndDate = form.TermEnd!.Value;
            Log("Dönem değişikliği", $"{term.Name} tarihleri {DateText.Range(term.StartDate, term.EndDate)} {term.EndDate.Year} olarak değiştirildi");
        }

        await _db.SaveChangesAsync();   // ayarlar ve işlem kayıtları birlikte kaydedilir
        await transaction.CommitAsync();
        TempData["SettingsSaved"] = true;
        return RedirectToAction("Index");
    }

    // "Tatil / muafiyet günü ekle" (satır içi form)
    [HttpPost("Holidays")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddHoliday(HolidayForm newHoliday)
    {
        var error = SettingsRules.ValidateHoliday(newHoliday);
        if (error != null)
        {
            var model = await new SettingsPageLoader(_db).LoadAsync();
            model.NewHoliday = newHoliday;
            model.HolidayFormOpen = true;
            model.HolidayError = error;
            return View("Index", model);
        }

        var term = await _db.Terms.FirstAsync(t => t.IsActive);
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
        return RedirectToAction("Index");
    }

    // Yanlış girilen tatili geri almak için "Sil" (tasarımda yok, istek üzerine eklendi)
    [HttpPost("Holidays/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteHoliday(int id)
    {
        var holiday = await _db.Holidays.FirstOrDefaultAsync(h => h.Id == id);
        if (holiday != null)
        {
            _db.Holidays.Remove(holiday);
            Log("Tatil silindi", $"{DateText.Range(holiday.StartDate, holiday.EndDate)} {holiday.Name} silindi");
            await _db.SaveChangesAsync();
        }
        return RedirectToAction("Index");
    }

    // Değer değiştiyse yeni değeri yazar ve işlem kaydı ekler; değişmediyse hiçbir şey yapmaz
    private void Change(List<Setting> settings, string key, string newValue, string sentence)
    {
        var setting = settings.Single(s => s.Key == key);
        if (setting.Value == newValue) return;
        setting.Value = newValue;
        Log("Ayar değişikliği", sentence);
    }

    private void Log(string action, string detail)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        _db.AuditLogs.Add(new AuditLog { UserId = userId, Action = action, Detail = detail });
    }
}
