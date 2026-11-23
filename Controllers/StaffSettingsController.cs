using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Personel Ayarlar sayfası (/Staff/Settings): aktif dönem, dönem ve sınav tarihleri, çalışma ve plan kuralları, İŞKUR boyunca en fazla gün, günlük ücret, bildirim anahtarları.
// Tatil ekle/sil StaffHolidaysController'dadır. Her değişiklik AuditLogs'a, aynı SaveChanges içinde yazılır.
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
            Audit.Add(_db, CurrentUser.Id(User), "Dönem değişikliği", $"Aktif dönem {term.Name} yerine {selected.Name} yapıldı");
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
        Change(settings, SettingKeys.HalfDaySplit, form.HalfDaySplit!.Value.ToString("HH:mm"),
            $"Yarım gün ayrımı {form.HalfDaySplit:HH:mm} olarak değiştirildi");
        Change(settings, SettingKeys.PlanOpenDay, form.PlanOpenDay.ToString(),
            $"Plan girme başlangıcı ayın {form.PlanOpenDay}. günü olarak değiştirildi");
        Change(settings, SettingKeys.PlanCloseDay, form.PlanCloseDay.ToString(),
            $"Plan girme bitişi ayın {form.PlanCloseDay}. günü olarak değiştirildi");
        Change(settings, SettingKeys.LeaveAllowanceDays, form.LeaveAllowance.ToString(),
            $"İzin hakkı (uzun dönem) {TurkishText.FromTo(current.LeaveAllowanceDays, form.LeaveAllowance)} değiştirildi");
        Change(settings, SettingKeys.LeaveAllowanceShortDays, form.LeaveAllowanceShort.ToString(),
            $"İzin hakkı (kısa dönem) {TurkishText.FromTo(current.LeaveAllowanceShortDays, form.LeaveAllowanceShort)} değiştirildi");
        Change(settings, SettingKeys.LeaveLongPeriodMonths, form.LeaveLongMonths.ToString(),
            $"Uzun dönem sınırı {form.LeaveLongMonths} ay olarak değiştirildi");
        Change(settings, SettingKeys.LeaveWarningDays, form.LeaveWarning.ToString(),
            $"İzin uyarısı kalan {form.LeaveWarning} gün olarak değiştirildi");
        Change(settings, SettingKeys.AbsenceLimitDays, form.AbsenceLimit.ToString(),
            $"Devamsızlık sınırı {TurkishText.FromTo(current.AbsenceLimitDays, form.AbsenceLimit)} değiştirildi");
        Change(settings, SettingKeys.AbsenceWarningDays, form.AbsenceWarning.ToString(),
            $"Devamsızlık uyarısı {form.AbsenceWarning} gün olarak değiştirildi");
        Change(settings, SettingKeys.ProgramMaxDays, form.ProgramMaxDays.ToString(),
            $"İŞKUR boyunca en fazla gün {form.ProgramMaxDays} olarak değiştirildi");
        Change(settings, SettingKeys.DailyWage, form.DailyWage.ToString(),
            $"Günlük ücret {form.DailyWage} TL olarak değiştirildi");
        Change(settings, SettingKeys.EmailNotifications, form.EmailNotifications.ToString().ToLower(),
            "E-posta ile bildirim " + (form.EmailNotifications ? "açıldı" : "kapatıldı"));
        Change(settings, SettingKeys.WorkDayReminders, form.WorkDayReminders.ToString().ToLower(),
            "Çalışma günü hatırlatması " + (form.WorkDayReminders ? "açıldı" : "kapatıldı"));

        ChangeTermDates(term, form);
        await _db.SaveChangesAsync();   // ayarlar ve işlem kayıtları birlikte kaydedilir
        await transaction.CommitAsync();
        TempData["SettingsSaved"] = true;
        return RedirectToAction("Index");
    }

    // Değer değiştiyse yeni değeri yazar ve işlem kaydı ekler; değişmediyse hiçbir şey yapmaz
    private void Change(List<Setting> settings, string key, string newValue, string sentence)
    {
        var setting = settings.Single(s => s.Key == key);
        if (setting.Value == newValue) return;
        setting.Value = newValue;
        Audit.Add(_db, CurrentUser.Id(User), "Ayar değişikliği", sentence);
    }

    // Dönem başlangıç/bitiş ve sınav tarihleri değiştiyse yazar; her değişiklik ayrı işlem kaydıdır
    private void ChangeTermDates(Term term, SettingsForm form)
    {
        if (term.StartDate != form.TermStart || term.EndDate != form.TermEnd)
        {
            term.StartDate = form.TermStart!.Value;
            term.EndDate = form.TermEnd!.Value;
            Audit.Add(_db, CurrentUser.Id(User), "Dönem değişikliği", $"{term.Name} tarihleri {DateText.Range(term.StartDate, term.EndDate)} {term.EndDate.Year} olarak değiştirildi");
        }
        if (term.MidtermStart != form.MidtermStart || term.MidtermEnd != form.MidtermEnd)
        {
            term.MidtermStart = form.MidtermStart;
            term.MidtermEnd = form.MidtermEnd;
            Audit.Add(_db, CurrentUser.Id(User), "Dönem değişikliği", $"{term.Name} vize tarihleri {ExamText(form.MidtermStart, form.MidtermEnd)}");
        }
        if (term.FinalStart != form.FinalStart || term.FinalEnd != form.FinalEnd)
        {
            term.FinalStart = form.FinalStart;
            term.FinalEnd = form.FinalEnd;
            Audit.Add(_db, CurrentUser.Id(User), "Dönem değişikliği", $"{term.Name} final tarihleri {ExamText(form.FinalStart, form.FinalEnd)}");
        }
    }

    private static string ExamText(DateOnly? start, DateOnly? end)
    {
        if (start == null) return "kaldırıldı";
        return $"{DateText.Range(start.Value, end!.Value)} {end.Value.Year} olarak değiştirildi";
    }

}
