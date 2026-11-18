using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin İzin / Mazeret sayfası (/Student/Requests): izin hakkı özeti, talep formu (izin, mazeret, sağlık raporu)
// ve "Taleplerim" listesi. Kurallar RequestRules ve LeaveRules'tadır; talep Pending olarak kaydedilir, personel
// Onaylar sayfasında karar verir. Hak aşılsa da talep gönderilebilir (sistem yalnızca uyarır, kararı personel verir).
// İsteğe bağlı belge AttachmentStore ile wwwroot dışına kaydedilir.
[Authorize(Roles = "Student")]
[Route("Student/Requests")]
public class StudentRequestsController : Controller
{
    private readonly AppDbContext _db;
    private readonly AttachmentStore _attachments;

    // IWebHostEnvironment: ASP.NET Core'un verdiği, proje klasörünün yolunu bilen nesne
    public StudentRequestsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _attachments = new AttachmentStore(env.ContentRootPath);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        // TempData: yönlendirmeden sonra bir kez okunan mesaj
        var model = new StudentRequestsViewModel { Sent = TempData["RequestSent"] != null, SentNote = TempData["RequestNote"] as string };
        return View(await FillAsync(model, student.Id));
    }

    // "Talebi Gönder". Öğrenci, formdan değil giriş yapan kullanıcıdan bulunur (başkası adına talep gönderilemez).
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(RequestForm form, IFormFile? attachment)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var existing = await _db.AbsenceRequests.Where(r => r.StudentId == student.Id).ToListAsync();
        var error = RequestRules.Validate(form.Type, form.StartDate, form.EndDate, form.Reason, form.Description, existing, today);
        if (error == null && attachment != null) error = AttachmentStore.Validate(attachment);
        if (error == null && !await ProgramStatus.IsActiveAsync(_db, student.Id)) error = "Programa katılımınız sona erdi; yeni talep gönderemezsiniz.";
        if (error != null)
        {
            // Hata: sayfa yazılan değerlerle yeniden gösterilir. Tarayıcı seçilen dosyayı geri dolduramaz.
            if (attachment != null) error += " Belgeyi yeniden seçin.";
            return View("Index", await FillAsync(new StudentRequestsViewModel { Form = form, Error = error }, student.Id));
        }

        string? attachmentPath = null;
        if (attachment != null) attachmentPath = await _attachments.SaveAsync(attachment);

        var start = form.StartDate!.Value;
        var end = form.Type == RequestType.Excuse ? start : form.EndDate!.Value;
        var duration = await LeaveData.DurationAsync(_db, student.Id, start, end);
        _db.AbsenceRequests.Add(new AbsenceRequest
        {
            StudentId = student.Id,
            Type = form.Type,
            StartDate = start,
            EndDate = end,
            Reason = form.Reason!.Trim(),
            Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim(),
            DurationDays = duration,
            AttachmentPath = attachmentPath,
            Status = ApprovalStatus.Pending,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["RequestSent"] = true;
        TempData["RequestNote"] = LeaveRules.ZeroDurationNote(form.Type, ApprovalStatus.Pending, duration);
        return RedirectToAction("Index");
    }

    private async Task<StudentRequestsViewModel> FillAsync(StudentRequestsViewModel model, int studentId)
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        model.Leave = await LeaveData.SummaryAsync(_db, studentId, rules);
        model.MyRequests = await GetMyRequestsAsync(studentId);
        return model;
    }

    // Bütün talepler (geçmiş yıllar dahil, gereksinim §2.4), en yeniden eskiye. Başvuru tarihi, kararı veren ve karar
    // tarihi de yazılır (gereksinim §5: personelin doldurduğu alanların son durumu öğrencinin formunda görünür).
    private async Task<List<MyRequestRow>> GetMyRequestsAsync(int studentId)
    {
        var requests = await _db.AbsenceRequests.Include(r => r.DecidedByUser)
            .Where(r => r.StudentId == studentId)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .ToListAsync();
        await LeaveData.RefreshPendingAsync(_db, requests);   // bekleyen talebin süresi güncel plandan

        var rows = new List<MyRequestRow>();
        foreach (var request in requests)
        {
            var status = LeaveRules.StatusChip(request.Status);
            var decision = $"Başvuru {request.CreatedAt.ToLocalTime():d MMM yyyy}";
            if (request.DecidedAt != null)
            {
                decision += $" · Karar: {request.DecidedByUser?.FullName ?? "Sistem"}, {request.DecidedAt.Value.ToLocalTime():d MMM yyyy}";
            }
            rows.Add(new MyRequestRow
            {
                TypeLabel = LeaveRules.TypeName(request.Type),
                DateText = $"{DateText.Range(request.StartDate, request.EndDate)} · {request.DurationDays:0.#} gün",
                DecisionText = decision,
                DurationNote = LeaveRules.ZeroDurationNote(request.Type, request.Status, request.DurationDays),
                StatusLabel = status.Label,
                ChipClass = status.ChipClass
            });
        }
        return rows;
    }

    private async Task<Student?> GetStudentAsync()
    {
        var userId = CurrentUser.Id(User);
        return await _db.Students.FirstOrDefaultAsync(s => s.UserId == userId);
    }
}
