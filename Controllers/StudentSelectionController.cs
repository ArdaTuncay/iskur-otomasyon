using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin gelecek hafta için çalışma günü seçtiği sayfa (/Student/Selection).
// Student sayfaları 150 satırı geçmesin diye StudentController'dan ayrıldı. Kurallar WorkDayRules'ta,
// haftanın günlerini hazırlayan kod SelectionWeekLoader'dadır.
[Authorize(Roles = "Student")]
[Route("Student/Selection")]
public class StudentSelectionController : Controller
{
    private readonly AppDbContext _db;

    public StudentSelectionController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();
        var closedMessage = await ClosedMessageAsync(student);
        if (closedMessage != null)
        {
            ViewData["Message"] = closedMessage;
            return View("Closed");
        }

        var week = await new SelectionWeekLoader(_db).LoadAsync(student);
        var model = new StudentSelectionViewModel
        {
            Monday = week.Monday,
            WorkHours = $"{week.Rules.WorkStart:HH:mm}–{week.Rules.WorkEnd:HH:mm}",
            MinDays = week.Rules.MinDaysPerWeek,
            MaxDays = week.Rules.MaxDaysPerWeek,
            Days = week.Days,
            // TempData: bir yönlendirmeden sonra sadece bir kez okunabilen mesaj kutusu
            Saved = TempData["Saved"] != null,
            ErrorMessage = TempData["Error"] as string
        };
        return View(model);
    }

    // Seçimi Onaya Gönder. Kurallar burada, sunucuda yeniden kontrol edilir.
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(List<DateOnly>? selectedDates)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();
        if (await ClosedMessageAsync(student) != null) return RedirectToAction("Index");   // sunucu da reddeder
        var requested = (selectedDates ?? new List<DateOnly>()).Distinct().ToList();

        // Transaction: işlemin hepsi birlikte kaydedilir ya da hiçbiri. Hata olursa (return) otomatik geri alınır.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Birimin satırı kilitlenir. Aynı birimden iki öğrenci aynı anda gönderirse ikincisi birincisi bitene kadar
        // bekler, sonra güncel kontenjanı görür; böylece son yer iki kişiye birden verilmez.
        await _db.Units.FromSqlInterpolated($"SELECT * FROM Units WITH (UPDLOCK) WHERE Id = {student.UnitId}").ToListAsync();

        var week = await new SelectionWeekLoader(_db).LoadAsync(student);
        var error = week.Rules.ValidateSelection(requested, week.Days, DateOnly.FromDateTime(DateTime.Now));
        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToAction("Index");
        }

        ApplyChanges(student, week, requested);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Saved"] = true;
        return RedirectToAction("Index");
    }

    // Gün seçimi kapalıysa nedeni: birim atanmamış (kontenjan birime göre) ya da programa katılım sona ermiş (pasif)
    private async Task<string?> ClosedMessageAsync(Student student)
    {
        if (!await ProgramStatus.IsActiveAsync(_db, student.Id)) return "Programa katılımınız sona erdi; çalışma günü seçemezsiniz.";
        if (student.Unit == null) return "Biriminiz henüz atanmadı. Fakülte Yönetimi biriminizi atadığında çalışma günlerinizi seçebilirsiniz.";
        return null;
    }

    private async Task<Student?> GetStudentAsync()
    {
        var userId = CurrentUser.Id(User);
        return await _db.Students.Include(s => s.Unit).FirstOrDefaultAsync(s => s.UserId == userId);
    }

    // Seçimi veritabanına yansıtır: yeni gün eklenir, reddedilen gün yeniden bekliyora döner,
    // işaretini kaldırdığı bekleyen gün silinir. Onaylı günlere dokunulmaz.
    private void ApplyChanges(Student student, SelectionWeekLoader.WeekData week, List<DateOnly> requested)
    {
        foreach (var day in week.Days)
        {
            var own = week.OwnSelections.FirstOrDefault(s => s.WorkDate == day.Date);
            if (own?.Status == ApprovalStatus.Approved) continue;

            var wanted = requested.Contains(day.Date);
            if (wanted && own == null)
            {
                _db.WorkDaySelections.Add(new WorkDaySelection
                {
                    StudentId = student.Id,
                    TermId = week.Term.Id,
                    UnitId = student.Unit!.Id,   // Submit, birimi olmayanı baştan geri çevirir
                    WorkDate = day.Date
                });
            }
            else if (wanted && own != null && own.Status == ApprovalStatus.Rejected)
            {
                // Yeni satır açılmaz (aynı öğrenci + tarih tek satır olabilir), eski satır yeniden bekliyora döner
                own.Status = ApprovalStatus.Pending;
                own.UnitId = student.Unit!.Id;
                own.CreatedAt = DateTime.UtcNow;
                own.DecidedByUserId = null;
                own.DecidedAt = null;
            }
            else if (!wanted && own != null && own.Status == ApprovalStatus.Pending)
            {
                _db.WorkDaySelections.Remove(own);
            }
        }
    }
}
