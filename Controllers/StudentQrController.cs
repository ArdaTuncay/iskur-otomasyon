using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin QR ile giriş/çıkış yaptığı sayfa (/Student/Qr). Öğrenci sayfadaki "Kamerayı Aç" ile (qr-scan.js) ya da
// telefonun kamera uygulamasıyla birimdeki kodu okutur; kod bu sayfanın adresini ve imzalı token'ı içerir.
// Sayfa özeti gösterir, kayıt "Onayla" düğmesiyle (POST) yapılır.
// Okutmanın kuralları QrScanEvaluator'dadır.
[Authorize(Roles = "Student")]
[Route("Student/Qr")]
public class StudentQrController : Controller
{
    private readonly AppDbContext _db;
    private readonly QrScanEvaluator _evaluator;

    public StudentQrController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _evaluator = new QrScanEvaluator(db, config);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? t)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var model = new StudentQrViewModel
        {
            WorkHours = $"{rules.WorkStart:HH:mm}–{rules.WorkEnd:HH:mm}",
            RefreshSeconds = rules.QrRefreshSeconds,
            Error = TempData["QrError"] as string,   // TempData: yönlendirmeden sonra bir kez okunan mesaj
            RecentActivities = await AttendanceHistory.GetRecentActivitiesAsync(_db, student.Id)
        };

        // Kayıttan sonra yönlendirilmişsek sonuç kartı
        if (TempData["QrIsCheckIn"] is bool isCheckIn)
        {
            model.Result = new QrResult
            {
                IsCheckIn = isCheckIn,
                TimeText = TempData["QrTime"] as string ?? "",
                UnitName = TempData["QrUnit"] as string ?? "",
                IsLate = TempData["QrLate"] is true,
                HasLessonConflict = TempData["QrLesson"] is true
            };
        }
        // Kod okutulup bağlantı açıldıysa: token'ı kontrol et, özet kartını göster
        else if (!string.IsNullOrEmpty(t))
        {
            var scan = await _evaluator.EvaluateAsync(student, t);
            if (scan.Error != null)
            {
                model.Error = scan.Error;
            }
            else
            {
                model.Confirm = new QrConfirm
                {
                    IsCheckIn = scan.IsCheckIn,
                    UnitName = scan.Unit!.Name,
                    Token = t,
                    TimeText = DateTime.Now.ToString("d MMMM · HH:mm")
                };
            }
        }
        return View(model);
    }

    // "Girişi Onayla" / "Çıkışı Onayla". Token burada yeniden doğrulanır; sayfa açıkken süresi dolmuş olabilir.
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(string t)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var scan = await _evaluator.EvaluateAsync(student, t);
        if (scan.Error != null)
        {
            TempData["QrError"] = scan.Error;
            return RedirectToAction("Index");
        }

        var now = DateTime.Now;
        var time = TimeOnly.FromDateTime(now);
        var isLate = false;
        var hasLessonConflict = false;
        if (scan.IsCheckIn)
        {
            // Geç giriş ve ders saatine denk gelen giriş işaretlenir, ama giriş engellenmez
            var lessonsToday = await _db.Lessons
                .Where(l => l.StudentId == student.Id && l.Term.IsActive && l.DayOfWeek == now.DayOfWeek)
                .ToListAsync();
            isLate = PlanRules.IsLate(scan.PlanDay!.Shift, time, scan.Rules!);   // vardiya başlangıcı + tolerans
            hasLessonConflict = scan.Rules!.IsDuringLesson(lessonsToday, time);

            _db.Attendances.Add(new Attendance
            {
                PlanDayId = scan.PlanDay.Id,
                CheckInAt = DateTime.UtcNow,
                IsLate = isLate,
                HasLessonConflict = hasLessonConflict
            });
        }
        else
        {
            // Çıkışta vardiyanın saati yazılır (tam gün 7, yarım gün 3,5): ayarlar sonradan değişse de kayıt bozulmaz
            scan.Attendance!.CheckOutAt = DateTime.UtcNow;
            scan.Attendance.Hours = PlanRules.Hours(scan.PlanDay!.Shift, scan.Rules!);
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Aynı anda iki okutma geldi (çift tıklama): plan gününe tek kayıt olabildiği için ikincisi buraya düşer
            TempData["QrError"] = "Bu işlem zaten kaydedilmiş. Son hareketlerinizi kontrol edin.";
            return RedirectToAction("Index");
        }

        TempData["QrIsCheckIn"] = scan.IsCheckIn;
        TempData["QrTime"] = time.ToString("HH:mm");
        TempData["QrUnit"] = scan.Unit!.Name;
        TempData["QrLate"] = isLate;
        TempData["QrLesson"] = hasLessonConflict;
        return RedirectToAction("Index");
    }

    private async Task<Student?> GetStudentAsync()
    {
        var userId = CurrentUser.Id(User);
        return await _db.Students.FirstOrDefaultAsync(s => s.UserId == userId);
    }
}
