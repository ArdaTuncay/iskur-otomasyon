using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Birimler ve Kontenjan sayfası (/Staff/Units): birim başına günlük kontenjanın değiştirilmesi.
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
        var units = await _db.Units.OrderBy(u => u.Id).ToListAsync();
        var students = await _db.Students.ToListAsync();
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());

        var model = new StaffUnitsViewModel
        {
            MinQuota = MinQuota,
            MaxQuota = MaxQuota,
            WeeklyDays = $"{rules.MinDaysPerWeek} – {rules.MaxDaysPerWeek}",
            WorkHours = $"{rules.WorkStart:HH:mm}–{rules.WorkEnd:HH:mm}",
            Saved = TempData["UnitsSaved"] != null,   // TempData: yönlendirmeden sonra bir kez okunan mesaj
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
        return View(model);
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

        TempData["UnitsSaved"] = true;
        return RedirectToAction("Index");
    }
}
