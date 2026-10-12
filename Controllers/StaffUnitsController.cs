using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Birimler ve Kontenjan sayfası (/Staff/Units): birim başına günlük kontenjanın değiştirilmesi ve yeni birim ekleme.
// Her değişiklik AuditLogs tablosuna bir satır olarak yazılır (Ayarlar > İşlem kayıtları).
[Authorize(Roles = "Staff")]
[Route("Staff/Units")]
public class StaffUnitsController : Controller
{
    // Birimler ekranındaki artır/azalt sınırı (Unit.DailyQuota üzerindeki [Range(1, 30)] ile aynı)
    private const int MinQuota = 1;
    private const int MaxQuota = 30;

    private readonly AppDbContext _db;

    public StaffUnitsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        return View(await BuildModelAsync());
    }

    // "Yeni birim ekle" formu. Hata varsa form açık ve girilen değerlerle sayfa yeniden gösterilir.
    [HttpPost("Add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(string? newUnitName, int? newUnitQuota)
    {
        var name = newUnitName?.Trim() ?? "";
        var error = await ValidateNewUnitAsync(name, newUnitQuota);
        if (error != null)
        {
            var model = await BuildModelAsync();
            model.UnitFormOpen = true;
            model.NewUnitName = newUnitName;
            model.NewUnitQuota = newUnitQuota;
            model.UnitError = error;
            return View("Index", model);
        }

        var staffId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        _db.Units.Add(new Unit { Name = name, DailyQuota = newUnitQuota!.Value });
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = staffId,
            Action = "Birim eklendi",
            Detail = $"{name} birimi eklendi (günlük kontenjan {newUnitQuota})"
        });
        await _db.SaveChangesAsync();   // birim ve işlem kaydı birlikte kaydedilir

        TempData["UnitsSaved"] = $"{name} birimi eklendi";
        return RedirectToAction("Index");
    }

    // Yeni birim kuralları: ad zorunlu, en fazla 100 karakter ve başka bir birimle aynı olamaz; kontenjan 1–30
    private async Task<string?> ValidateNewUnitAsync(string name, int? quota)
    {
        if (name.Length == 0) return "Birim adı boş olamaz.";
        if (name.Length > 100) return "Birim adı en fazla 100 karakter olabilir.";
        if (quota == null || quota < MinQuota || quota > MaxQuota)
        {
            return $"Günlük kontenjan {MinQuota} ile {MaxQuota} arasında olmalı.";
        }

        // Büyük/küçük harf farkı aynı ad sayılır ("bilgi işlem" = "Bilgi İşlem")
        var turkish = new System.Globalization.CultureInfo("tr-TR");
        var names = await _db.Units.Select(u => u.Name).ToListAsync();
        if (names.Any(n => n.ToLower(turkish) == name.ToLower(turkish))) return "Bu adla bir birim zaten var.";
        return null;
    }

    // Sayfanın verisi: birimler, öğrenci sayıları ve genel kurallar
    private async Task<StaffUnitsViewModel> BuildModelAsync()
    {
        var units = await _db.Units.OrderBy(u => u.Id).ToListAsync();
        var students = await _db.Students.ToListAsync();
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());

        var model = new StaffUnitsViewModel
        {
            MinQuota = MinQuota,
            MaxQuota = MaxQuota,
            WeeklyDays = $"{rules.MinDaysPerWeek} – {rules.MaxDaysPerWeek}",
            WorkHours = $"{rules.WorkStart:HH:mm}–{rules.WorkEnd:HH:mm}",
            SavedMessage = TempData["UnitsSaved"] as string,   // TempData: yönlendirmeden sonra bir kez okunan mesaj
            Error = TempData["UnitsError"] as string
        };
        foreach (var unit in units)
        {
            model.Units.Add(new UnitRow
            {
                Id = unit.Id,
                Name = unit.Name,
                StudentCount = students.Count(s => s.UnitId == unit.Id),
                DailyQuota = unit.DailyQuota
            });
        }
        return model;
    }

    // "Değişiklikleri kaydet". quotas: birim numarası -> yeni kontenjan (formdaki quotas[3]=8 gibi alanlar)
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(Dictionary<int, int> quotas)
    {
        var units = await _db.Units.ToListAsync();
        var staffId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Önce hepsini kontrol et: biri bile sınır dışıysa hiçbir şey kaydedilmez
        foreach (var pair in quotas)
        {
            if (pair.Value < MinQuota || pair.Value > MaxQuota || units.All(u => u.Id != pair.Key))
            {
                TempData["UnitsError"] = $"Kontenjan {MinQuota} ile {MaxQuota} arasında olmalı. Hiçbir değişiklik kaydedilmedi.";
                return RedirectToAction("Index");
            }
        }

        // Sadece değişen birimler güncellenir; her değişiklik için bir işlem kaydı yazılır
        foreach (var unit in units)
        {
            if (!quotas.TryGetValue(unit.Id, out var newQuota) || newQuota == unit.DailyQuota) continue;

            _db.AuditLogs.Add(new AuditLog
            {
                UserId = staffId,
                Action = "Kontenjan değişikliği",
                Detail = $"{unit.Name} kontenjanı {TurkishText.FromTo(unit.DailyQuota, newQuota)} değiştirildi"
            });
            unit.DailyQuota = newQuota;
        }
        await _db.SaveChangesAsync();   // birim ve işlem kayıtları birlikte kaydedilir

        TempData["UnitsSaved"] = "Kontenjanlar kaydedildi";
        return RedirectToAction("Index");
    }
}
